using Microsoft.AspNetCore.Identity;
using Newtonsoft.Json.Linq;
using PickMeUp.Backend.Repositories.Interfaces;
using PickMeUp.Backend.Services.Interfaces;
using PickMeUp.Shared.DTO;
using PickMeUp.Shared.Models;
using static System.Net.WebRequestMethods;

namespace PickMeUp.Backend.Services
{
    public sealed class DriveService : IDriveService
    {
        private readonly IDriveRepository _repo;
        private readonly IAccountService _account;
        private readonly IGoogleService _google;


        public DriveService(IDriveRepository repo, IAccountService account, IGoogleService google)
        {
            _repo = repo;
            _account = account;
            _google = google;
        }

        //Creates the drive
        public async Task<int> CreateAsync(DriveDto dto, CancellationToken ct = default)
        {
            // Decay & ban check
            var status = await _account.GetStatusAsync(dto.DriverId, applyDecay: true);
            if (status.BannedUntilUtc <= DateTime.UtcNow)
                throw new InvalidOperationException($"Banned until {status.BannedUntilUtc:yyyy-MM-dd HH:mm 'UTC'}");

            // Map DTO -> entity
            var entity = new Drive
            {
                DriverId = dto.DriverId,
                StartLocation = dto.StartLocation?.Trim() ?? "",
                Destination = dto.Destination?.Trim() ?? "",
                DepartureTimeUtc = dto.DepartureTimeUtc,
                Seats = dto.Seats,
                Toll = dto.Toll,
                EncodedPolyline = dto.EncodedPolyline,
                VehicleId = dto.VehicleId
            };

            return await _repo.CreateAsync(entity, ct);
        }

        //Searches the drives for those which are around the desired time.
        public async Task<List<DriveDto>> SearchAsync(
        double pickupLat, double pickupLng, DateTime desiredUtc, int windowMinutes, int? minSeats, CancellationToken ct)
        {
            // 1) broad candidate set
            var broadMin = desiredUtc.AddHours(-2);
            var broadMax = desiredUtc.AddHours(2);
            var candidates = await _repo.QueryDrivesAsync(broadMin, broadMax, minSeats, ct);
            if (candidates.Count == 0) return new List<DriveDto>();

            // 2) compute ETA = departure + travel(start -> pickup)
            var results = new List<(DriveDto dto, DateTime etaUtc)>(candidates.Count);

            using var gate = new SemaphoreSlim(5);
            var tasks = candidates.Select(async row =>
            {
                await gate.WaitAsync(ct);
                try
                {
                    // geocode driver start (server-side GoogleService)
                    var start = await _google.GeocodeAsync(row.StartLocation, ct);
                    if (start == null) return; // skip if cannot geocode

                    var travelSeconds = await _google.GetTravelTimeAsync(
                        originLat: start.Latitude,
                        originLng: start.Longitude,
                        destLat: pickupLat,
                        destLng: pickupLng,
                        ct: ct);

                    if (travelSeconds < 0) return;

                    var depUtc = DateTime.SpecifyKind(row.DepartureTimeUtc, DateTimeKind.Utc);
                    var etaUtc = depUtc.AddSeconds(travelSeconds);

                    // map row -> dto BEFORE adding to the (DriveDto, DateTime) list
                    var dto = MapRowToDto(row);
                    results.Add((dto, etaUtc));
                }
                finally { gate.Release(); }
            }).ToArray();

            await Task.WhenAll(tasks);

            // 3) filter by ETA window ±
            var minEta = desiredUtc.AddMinutes(-windowMinutes);
            var maxEta = desiredUtc.AddMinutes(windowMinutes);

            return results
                .Where(r => r.etaUtc >= minEta && r.etaUtc <= maxEta)
                .OrderBy(r => Math.Abs((r.etaUtc - desiredUtc).TotalMinutes))
                .Select(r => r.dto)
                .ToList();
        }

        //(For future use)Retrieves this user's drives
        public async Task<List<DriveDto>> GetMyDrivesAsync(int driverUserId, string when, CancellationToken ct = default)
        {
            var now = DateTime.UtcNow;
            bool upcoming = string.Equals(when, "upcoming", StringComparison.OrdinalIgnoreCase);
            var rows = await _repo.QueryMyDrivesAsync(driverUserId, now, upcoming, ct);
            return rows.Select(MapRowToDto).ToList();
        }

        //(For future use)Retrieves this user's rides
        public async Task<List<DriveDto>> GetMyRidesAsync(int userId, string when, CancellationToken ct = default)
        {
            var now = DateTime.UtcNow;
            bool upcoming = string.Equals(when, "upcoming", StringComparison.OrdinalIgnoreCase);
            var rows = await _repo.QueryMyRidesAsync(userId, now, upcoming, ct);
            return rows.Select(MapRowToDto).ToList();
        }

        //Retrieves the passenger list of a drive
        public Task<List<PassengerForRatingDto>> GetPassengersForRatingAsync(int driveId, CancellationToken ct = default)
            => _repo.GetPassengersForRatingAsync(driveId, ct);

        //Deletes the drive of with drive id of id
        public async Task DeleteAsync(int id, int requesterUserId, CancellationToken ct = default)
        {
            var drive = await _repo.GetByIdAsync(id, ct) ?? throw new KeyNotFoundException("Drive not found.");
            if (drive.DriverId != requesterUserId) throw new UnauthorizedAccessException("Only the driver can delete this drive.");
            await _repo.DeleteAsync(drive, ct);
        }

        //Changes a row to drivedto
        private static DriveDto MapRowToDto(DriveListRow x) => new()
        {
            Id = x.Id,
            DriverId = x.DriverId,
            StartLocation = x.StartLocation,
            Destination = x.Destination,
            DepartureTimeUtc = x.DepartureTimeUtc,
            Toll = x.Toll,
            EncodedPolyline = x.EncodedPolyline,

            DriverFullName = x.DriverFullName,
            DriverProfilePhotoUrl = x.DriverProfilePhotoUrl,
            DriverRating = x.DriverAvg,
            DriverRatingCount = x.DriverCount,

            VehicleMake = x.VehicleMake,
            VehicleModel = x.VehicleModel,
            VehicleColor = x.VehicleColor,
            VehicleLicensePlate = x.VehicleLicensePlate
        };

        //Gets a drive by its id
        public async Task<DriveDto?> GetByIdAsync(int id, CancellationToken ct = default)
        {
            var d = await _repo.GetByIdAsync(id, ct);   // repo already has this (returns Drive)
            if (d == null) return null;

            return new DriveDto
            {
                Id = d.Id,
                DriverId = d.DriverId,
                StartLocation = d.StartLocation,
                Destination = d.Destination,
                DepartureTimeUtc = d.DepartureTimeUtc, 
                Toll = d.Toll,
                Seats = d.Seats,
                EncodedPolyline = d.EncodedPolyline,
            };
        }


    }
}
