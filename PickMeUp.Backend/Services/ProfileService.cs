using PickMeUp.Backend.Repositories.Interfaces;
using PickMeUp.Backend.Services.Interfaces;
using PickMeUp.Shared.DTO;
using PickMeUp.Shared.Models;

namespace PickMeUp.Backend.Services
{
    public sealed class ProfileService : IProfileService
    {
        private readonly IProfileRepository _profiles;
        private readonly IRatingsRepository _ratings;
        private readonly IVehicleRepository _vehicles;

        public ProfileService(IProfileRepository profiles, IRatingsRepository ratings, IVehicleRepository vehicles)
        {
            _profiles = profiles;
            _ratings = ratings;
            _vehicles = vehicles;
        }

        //Gets a user's profile
        public async Task<ProfileDto> GetByUserIdAsync(int userId, CancellationToken ct = default)
        {
            // 1) Profile (null -> 404)
            var p = await _profiles.GetByUserIdAsync(userId)
                    ?? throw new KeyNotFoundException("Profile not found.");

            // 2) Ratings tuple (nullable) -> coalesce to (0m, 0)
            var agg = await _ratings.GetSummaryAsync(userId, ct);
            (decimal avg, int count) = agg ?? (0m, 0);

            // 3) Vehicles (repo might return null) -> coalesce to empty
            var vehicles = await _vehicles.GetByUserAsync(userId)
                          ?? Enumerable.Empty<Vehicle>();

            var vehicleDtos = vehicles.Select(v => new VehicleDto
            {
                Id = v.VehicleId,            
                Make = v.Make,
                Model = v.Model,
                LicensePlate = v.LicensePlate,
                Color = v.Color, 
            }).ToList();

            // 4) Build DTO (Rating is decimal per your change)
            return new ProfileDto
            {
                UserId = p.UserId,
                FullName = p.FullName,
                ProfilePhotoUrl = p.ProfilePhotoUrl,
                IdScanAccepted = p.IdScanAccepted,
                LicenseScanAccepted = p.LicenseScanAccepted,
                Rating = avg,                  // decimal
                RatingCount = count,
                Vehicles = vehicleDtos
            };
        }

        //For later use, if wanting a profile thats more public with less info
        public Task<ProfileDto> GetPublicAsync(int userId, CancellationToken ct = default)
        {
            // For now return the same shape; if you want a limited public view,
            // map fewer fields here.
            return GetByUserIdAsync(userId, ct);
        }

        //Updates the profile
        public async Task UpdateProfileAsync(int userId, UpdateProfileRequest req, CancellationToken ct = default)
        {
            var profile = await _profiles.GetByUserIdAsync(userId)
                          ?? throw new KeyNotFoundException("Profile not found.");

            if (!string.IsNullOrWhiteSpace(req.FullName))
                profile.FullName = req.FullName.Trim();

            //For later to change profile pic
            /*if (req.ProfilePhotoUrl is not null)
                profile.ProfilePhotoUrl = string.IsNullOrWhiteSpace(req.ProfilePhotoUrl)
                    ? null
                    : req.ProfilePhotoUrl.Trim();*/

            if (req.IdScanAccepted.HasValue)
                profile.IdScanAccepted = req.IdScanAccepted.Value;

            if (req.LicenseScanAccepted.HasValue)
                profile.LicenseScanAccepted = req.LicenseScanAccepted.Value;

            // If your UpdateAsync allows CT, pass it; otherwise call the overload without CT.
            await _profiles.UpdateAsync(profile);
        }
    }
}
