using PickMeUp.Shared.DTO;

namespace PickMeUp.Backend.Services.Interfaces
{
    public interface IDriveService
    {
        Task<int> CreateAsync(DriveDto dto, CancellationToken ct = default);
        Task<List<DriveDto>> SearchAsync(double pickupLat, double pickupLng, DateTime desiredUtc, int windowMinutes, int? minSeats, CancellationToken ct);
        Task<List<DriveDto>> GetMyDrivesAsync(int driverUserId, string when, CancellationToken ct = default);
        Task<List<DriveDto>> GetMyRidesAsync(int userId, string when, CancellationToken ct = default);
        Task<List<PassengerForRatingDto>> GetPassengersForRatingAsync(int driveId, CancellationToken ct = default);
        Task DeleteAsync(int id, int requesterUserId, CancellationToken ct = default);

        Task<DriveDto?> GetByIdAsync(int id, CancellationToken ct = default);
    }

}
