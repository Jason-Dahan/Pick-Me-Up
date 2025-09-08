using Microsoft.EntityFrameworkCore;
using PickMeUp.Backend.Data;
using PickMeUp.Backend.Repositories.Interfaces;
using PickMeUp.Shared.DTO;
using PickMeUp.Shared.Models;

namespace PickMeUp.Backend.Repositories
{
    public sealed class DriveRepository : IDriveRepository
    {
        private readonly ApplicationDbContext _db;
        public DriveRepository(ApplicationDbContext db) => _db = db;

        //Creates a drive
        public async Task<int> CreateAsync(Drive drive, CancellationToken ct = default)
        {
            _db.Drives.Add(drive);
            await _db.SaveChangesAsync(ct);
            return drive.Id;
        }

        //Gets a drive by id
        public Task<Drive?> GetByIdAsync(int id, CancellationToken ct = default)
            => _db.Drives.FirstOrDefaultAsync(d => d.Id == id, ct);

        //Deletes a drive from db
        public async Task DeleteAsync(Drive drive, CancellationToken ct = default)
        {
            _db.Drives.Remove(drive);
            await _db.SaveChangesAsync(ct);
        }

        //Creates a list based of minUtc and maxUtc and minSeats
        public async Task<List<DriveListRow>> QueryDrivesAsync(
    DateTime? minUtc, DateTime? maxUtc, int? minSeats, CancellationToken ct = default)
        {
            var q =
                from d in _db.Drives
                join p in _db.Profiles on d.DriverId equals p.UserId
                join u in _db.Users on p.UserId equals u.Id
                join v in _db.Vehicles on d.VehicleId equals v.VehicleId
                join rAgg in _db.Ratings on d.DriverId equals rAgg.UserId into rr
                from r in rr.DefaultIfEmpty()
                where (!minSeats.HasValue || d.Seats >= minSeats.Value)
                   && (!minUtc.HasValue || d.DepartureTimeUtc >= minUtc.Value)
                   && (!maxUtc.HasValue || d.DepartureTimeUtc <= maxUtc.Value)
                select new DriveListRow
                {
                    Id = d.Id,
                    DriverId = d.DriverId,
                    StartLocation = d.StartLocation,
                    Destination = d.Destination,
                    DepartureTimeUtc = d.DepartureTimeUtc,
                    Toll = d.Toll,
                    EncodedPolyline = d.EncodedPolyline,
                    DriverFullName = p.FullName,
                    DriverProfilePhotoUrl = p.ProfilePhotoUrl,
                    VehicleMake = v.Make,
                    VehicleModel = v.Model,
                    VehicleColor = v.Color,
                    VehicleLicensePlate = v.LicensePlate,

                    DriverAvg = r == null ? 0 : (r.AvgRating ?? 0m),
                    DriverCount = r == null ? 0 : (r.RatingCount),

                    DriverBannedUntilUtc = u.BannedUntilUtc
                };

            return await q.AsNoTracking().ToListAsync(ct);
        }

        //Queries the user's drives - future use
        public async Task<List<DriveListRow>> QueryMyDrivesAsync(int driverId, DateTime nowUtc, bool upcoming, CancellationToken ct = default)
        {
            var q =
                from d in _db.Drives
                where d.DriverId == driverId
                join p in _db.Profiles on d.DriverId equals p.UserId
                join v in _db.Vehicles on d.VehicleId equals v.VehicleId
                join rAgg in _db.Ratings on d.DriverId equals rAgg.UserId into rr
                from r in rr.DefaultIfEmpty()
                where upcoming ? d.DepartureTimeUtc >= nowUtc : d.DepartureTimeUtc < nowUtc
                orderby d.DepartureTimeUtc descending
                select new DriveListRow
                {
                    Id = d.Id,
                    DriverId = d.DriverId,
                    StartLocation = d.StartLocation,
                    Destination = d.Destination,
                    DepartureTimeUtc = d.DepartureTimeUtc,
                    Toll = d.Toll,
                    EncodedPolyline = d.EncodedPolyline,
                    DriverFullName = p.FullName,
                    DriverProfilePhotoUrl = p.ProfilePhotoUrl,
                    VehicleMake = v.Make,
                    VehicleModel = v.Model,
                    VehicleColor = v.Color,
                    VehicleLicensePlate = v.LicensePlate,
                    DriverAvg = (r!.AvgRating ?? 0m),
                    DriverCount = r!.RatingCount,
                    DriverBannedUntilUtc = null
                };

            return await q.AsNoTracking().ToListAsync(ct);
        }

        //Queries the rides - future use
        public async Task<List<DriveListRow>> QueryMyRidesAsync(int userId, DateTime nowUtc, bool upcoming, CancellationToken ct = default)
        {
            var q =
                from rp in _db.RideParticipants
                where rp.UserId == userId
                join d in _db.Drives on rp.DriveId equals d.Id
                join p in _db.Profiles on d.DriverId equals p.UserId
                join v in _db.Vehicles on d.VehicleId equals v.VehicleId
                join rAgg in _db.Ratings on d.DriverId equals rAgg.UserId into rr
                from r in rr.DefaultIfEmpty()
                where upcoming ? d.DepartureTimeUtc >= nowUtc : d.DepartureTimeUtc < nowUtc
                orderby d.DepartureTimeUtc descending
                select new DriveListRow
                {
                    Id = d.Id,
                    DriverId = d.DriverId,
                    StartLocation = d.StartLocation,
                    Destination = d.Destination,
                    DepartureTimeUtc = d.DepartureTimeUtc,
                    Toll = d.Toll,
                    EncodedPolyline = d.EncodedPolyline,
                    DriverFullName = p.FullName,
                    DriverProfilePhotoUrl = p.ProfilePhotoUrl,
                    VehicleMake = v.Make,
                    VehicleModel = v.Model,
                    VehicleColor = v.Color,
                    VehicleLicensePlate = v.LicensePlate,
                    DriverAvg = (r!.AvgRating ?? 0m),
                    DriverCount = r!.RatingCount,
                    DriverBannedUntilUtc = null
                };

            return await q.AsNoTracking().ToListAsync(ct);
        }

        //Returns the passengers of the drive
        public async Task<List<PassengerForRatingDto>> GetPassengersForRatingAsync(int driveId, CancellationToken ct = default)
        {
            var exists = await _db.Drives.AnyAsync(d => d.Id == driveId, ct);
            if (!exists) return new List<PassengerForRatingDto>();

            var rows =
                from rp in _db.RideParticipants
                where rp.DriveId == driveId
                join p in _db.Profiles on rp.UserId equals p.UserId
                join rAgg in _db.Ratings on p.UserId equals rAgg.UserId into rr
                from r in rr.DefaultIfEmpty()
                select new PassengerForRatingDto
                {
                    UserId = p.UserId,
                    FullName = p.FullName,
                    ProfilePhotoUrl = p.ProfilePhotoUrl,
                    CurrentRating = (double)(r!.AvgRating ?? 0m)
                };

            return await rows.AsNoTracking().ToListAsync(ct);
        }


    }
}
