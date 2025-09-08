using PickMeUp.Shared.DTO;

namespace PickMeUp.Backend.Services.Interfaces
{
    public interface IRatingsService
    {
        Task RateDriver(int driverUserId, byte score, CancellationToken ct = default);
        Task BatchRatePassengersAsync(IEnumerable<RatingDto> ratings, CancellationToken ct = default);
        Task<RatingSummaryDto> GetSummaryAsync(int userId, CancellationToken ct = default);
    }
}
