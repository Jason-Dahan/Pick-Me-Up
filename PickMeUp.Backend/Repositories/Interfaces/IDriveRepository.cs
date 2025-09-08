using PickMeUp.Shared.DTO;
using PickMeUp.Shared.Models;

namespace PickMeUp.Backend.Repositories.Interfaces
{
    public interface IDriveRepository
    {
        Task<int> CreateAsync(Drive drive, CancellationToken ct = default);
        Task<Drive?> GetByIdAsync(int id, CancellationToken ct = default);
        Task DeleteAsync(Drive drive, CancellationToken ct = default);

        Task<List<DriveListRow>> QueryDrivesAsync(DateTime? minUtc, DateTime? maxUtc, int? minSeats, CancellationToken ct = default);
        Task<List<DriveListRow>> QueryMyDrivesAsync(int driverId, DateTime nowUtc, bool upcoming, CancellationToken ct = default);
        Task<List<DriveListRow>> QueryMyRidesAsync(int userId, DateTime nowUtc, bool upcoming, CancellationToken ct = default);
        Task<List<PassengerForRatingDto>> GetPassengersForRatingAsync(int driveId, CancellationToken ct = default);
    }

}
