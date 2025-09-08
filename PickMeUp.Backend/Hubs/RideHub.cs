using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using PickMeUp.Backend.Data;
using PickMeUp.Backend.Services.Interfaces;
using PickMeUp.Shared.Models;

namespace PickMeUp.Backend.Hubs
{
    public class RideHub : Hub
    {
        private readonly ApplicationDbContext _context;
        private readonly IAccountService _account;

        // Per-driver request queues
        private static readonly ConcurrentDictionary<int, Queue<RideRequest>> RequestQueues
            = new();

        // Tracks if a driver is actively processing a request
        private static readonly ConcurrentDictionary<int, bool> DriverBusy
            = new();

        public RideHub(ApplicationDbContext context, IAccountService account)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _account = account ?? throw new ArgumentNullException(nameof(account));
        }

        public async Task RegisterUser(int userId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user-{userId}");

            // If there is a pending request for this driver, push it again (e.g., after reconnect)
            if (RequestQueues.TryGetValue(userId, out var q) && q.Count > 0)
            {
                await SendNextRequestToDriver(userId);
            }
        }

        // Called by driver to update location
        public async Task UpdateDriverLocation(double lat, double lng, int driveId)
        {
            // Send to all hitchhikers tracking this drive
            await Clients.Group($"drive-{driveId}").SendAsync("DriverLocationUpdated", lat, lng);
        }

        // Called by hitchhiker to start/stop listening to a specific drive
        public Task JoinDriveGroup(int driveId) =>
            Groups.AddToGroupAsync(Context.ConnectionId, $"drive-{driveId}");

        public Task LeaveDriveGroup(int driveId) =>
            Groups.RemoveFromGroupAsync(Context.ConnectionId, $"drive-{driveId}");

        // Hitchhiker sends a request
        public async Task SendRideRequest(
            int driverUserId, int hitchhikerUserId, int driveId, string origin, string destination)
        {
            // 0) Banned check (new schema: Users.BannedUntilUtc / Strikes)
            var isBanned = await _account.IsBannedAsync(hitchhikerUserId);
            if (isBanned)
            {
                var bannedUntil = await _account.GetBanEndDateAsync(hitchhikerUserId);
                await Clients.Group($"user-{hitchhikerUserId}")
                    .SendAsync("BannedStatus", new { BannedUntilUtc = bannedUntil });
                return;
            }

            // 1) Drive must exist and have seats
            var drive = await _context.Drives.FirstOrDefaultAsync(d => d.Id == driveId);
            if (drive is null || drive.Seats <= 0)
            {
                await Clients.Group($"user-{hitchhikerUserId}")
                    .SendAsync("RideRequestResponse", new { Accepted = false, Reason = "No seats available" });
                return;
            }

            // 2) Hitchhiker profile (for display)
            var profile = await _context.Profiles.AsNoTracking()
                               .FirstOrDefaultAsync(p => p.UserId == hitchhikerUserId);
            if (profile is null) return;

            // 3) Hitchhiker rating aggregate (from dbo.Ratings)
            var rating = await _context.Ratings.AsNoTracking()
                              .Where(r => r.UserId == hitchhikerUserId)
                              .Select(r => r.AvgRating.HasValue ? (double)r.AvgRating.Value : 0.0)
                              .SingleOrDefaultAsync();

            // 4) Enqueue for the driver
            var request = new RideRequest
            {
                HitchhikerUserId = hitchhikerUserId,
                DriveId = driveId,
                FullName = profile.FullName,
                ProfilePhotoUrl = profile.ProfilePhotoUrl ?? string.Empty,
                Rating = rating,
                Origin = origin,
                Destination = destination
            };

            var queue = RequestQueues.GetOrAdd(driverUserId, _ => new Queue<RideRequest>());
            lock (queue) { queue.Enqueue(request); }

            if (!DriverBusy.GetOrAdd(driverUserId, false))
                await SendNextRequestToDriver(driverUserId);
        }

        // Driver responds
        public async Task RespondToRideRequest(int hitchhikerUserId, int driveId, bool accepted)
        {
            var drive = await _context.Drives
                .Include(d => d.Participants)
                .FirstOrDefaultAsync(d => d.Id == driveId);

            if (drive == null)
                return;

            if (accepted)
            {
                if (!drive.Participants.Any(p => p.UserId == hitchhikerUserId))
                {
                    _context.RideParticipants.Add(new RideParticipant { DriveId = driveId, UserId = hitchhikerUserId });
                }
                if (drive.Seats > 0)
                    drive.Seats -= 1;

                await _context.SaveChangesAsync();
            }

            // notify hitchhiker via user-group
            await Clients.Group($"user-{hitchhikerUserId}")
                .SendAsync("RideRequestResponse", new { Accepted = accepted, DriveId = driveId });

            // dequeue the handled request (by driver id)
            if (RequestQueues.TryGetValue(drive.DriverId, out var q))
            {
                lock (q) { if (q.Count > 0) q.Dequeue(); }
            }

            // Continue or drain
            if (accepted && drive.Seats > 0)
            {
                await SendNextRequestToDriver(drive.DriverId);
            }
            else
            {
                if (RequestQueues.TryGetValue(drive.DriverId, out var queue))
                {
                    while (true)
                    {
                        RideRequest? pending = null;
                        lock (queue) { if (queue.Count > 0) pending = queue.Dequeue(); else break; }
                        if (pending != null)
                        {
                            await Clients.Group($"user-{pending.HitchhikerUserId}")
                                .SendAsync("RideRequestResponse", new { Accepted = false, Reason = "Ride is full" });
                        }
                    }
                }
                DriverBusy[drive.DriverId] = false;
            }
        }

        // Sends the next pending request to the driver
        private async Task SendNextRequestToDriver(int driverUserId)
        {
            if (!RequestQueues.TryGetValue(driverUserId, out var queue))
            { DriverBusy[driverUserId] = false; return; }

            RideRequest? next;
            lock (queue)
            {
                if (queue.Count == 0) { DriverBusy[driverUserId] = false; return; }
                next = queue.Peek();
            }

            DriverBusy[driverUserId] = true;

            await Clients.Group($"user-{driverUserId}")
                .SendAsync("RideRequestReceived", new
                {
                    next.HitchhikerUserId,
                    next.FullName,
                    next.ProfilePhotoUrl,
                    next.Rating,
                    next.DriveId,
                    next.Origin,
                    next.Destination
                });
        }

        public async Task NotifyRidePaid(int driverUserId, int driveId)
        {
            await Clients.Group($"user-{driverUserId}")
                .SendAsync("RidePaid", /*hitchhiker*/ 0, driveId);
        }

        public async Task ReportDriverNoShow(int driverUserId, int driveId, int hitchhikerUserId)
        {
            // 1) add a strike to the driver (new schema)
            await _account.AddStrikeAsync(driverUserId);

            // 2) remove the hitchhiker from participants and free seat
            var drive = await _context.Drives.Include(d => d.Participants)
                                             .FirstOrDefaultAsync(d => d.Id == driveId);
            if (drive != null)
            {
                var part = drive.Participants.FirstOrDefault(p => p.UserId == hitchhikerUserId);
                if (part != null)
                {
                    _context.RideParticipants.Remove(part);
                    drive.Seats += 1;
                }
                await _context.SaveChangesAsync();
            }

            // 3) notify the driver
            await Clients.Group($"user-{driverUserId}")
                .SendAsync("NoShowReportedByHitchhiker", hitchhikerUserId, driveId);
        }

        public async Task ReportHitchhikerNoShow(int driveId, int hitchhikerUserId)
        {
            // 1) add a strike to the hitchhiker
            await _account.AddStrikeAsync(hitchhikerUserId);

            // 2) remove participant and free seat
            var drive = await _context.Drives.Include(d => d.Participants)
                                             .FirstOrDefaultAsync(d => d.Id == driveId);
            if (drive != null)
            {
                var part = drive.Participants.FirstOrDefault(p => p.UserId == hitchhikerUserId);
                if (part != null)
                {
                    _context.RideParticipants.Remove(part);
                    drive.Seats += 1;
                    await _context.SaveChangesAsync();
                }
            }

            // 3) notify the hitchhiker
            await Clients.Group($"user-{hitchhikerUserId}")
                .SendAsync("MarkedNoShowByDriver", driveId);
        }

        public async Task HitchhikerCancelRide(int driverUserId, int driveId, int hitchhikerUserId, string? hitchName)
        {
            var drive = await _context.Drives
                .Include(d => d.Participants)
                .SingleOrDefaultAsync(d => d.Id == driveId);

            if (drive != null)
            {
                var part = drive.Participants.FirstOrDefault(p => p.UserId == hitchhikerUserId);
                if (part != null)
                {
                    _context.RideParticipants.Remove(part);
                    drive.Seats += 1;
                    await _context.SaveChangesAsync();
                }
            }

            await Clients.Group($"user-{driverUserId}")
                .SendAsync("HitchhikerCancelledRide", driveId, hitchhikerUserId, hitchName ?? "Passenger");
        }

        public async Task DriverCancelDrive(int driveId)
        {
            await Clients.Group($"drive-{driveId}")
                .SendAsync("DriverCancelledDrive", driveId);
        }

        // Simple request structure
        private class RideRequest
        {
            public int HitchhikerUserId { get; set; }
            public int DriveId { get; set; }
            public string FullName { get; set; } = string.Empty;
            public string ProfilePhotoUrl { get; set; } = string.Empty;
            public double Rating { get; set; }
            public string? Origin { get; set; }
            public string? Destination { get; set; }
        }
    }
}
