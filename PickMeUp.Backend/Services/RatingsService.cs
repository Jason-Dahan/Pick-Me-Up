using PickMeUp.Backend.Repositories.Interfaces;
using PickMeUp.Backend.Services.Interfaces;
using PickMeUp.Shared.DTO;

namespace PickMeUp.Backend.Services
{
    public sealed class RatingsService : IRatingsService
    {
        private readonly IRatingsRepository _repo;
        public RatingsService(IRatingsRepository repo) => _repo = repo;

        //Rates the Driver
        public Task RateDriver(int driverUserId, byte score, CancellationToken ct = default)
        {
            ValidateScore(score);
            return _repo.AddScoreAsync(driverUserId, score, ct);
        }

        //Collects all the ratings of the passengers and distributes them
        public async Task BatchRatePassengersAsync(IEnumerable<RatingDto> ratings, CancellationToken ct = default)
        {
            if (ratings is null)
                throw new ArgumentNullException(nameof(ratings));
            var payload = new List<(int receiverId, byte rating)>();
            foreach (var r in ratings)
            {
                var score = (byte)r.Rating;
                ValidateScore(score);                  // throws if out of range
                payload.Add((r.ReceiverId, score));
            }
            if (payload.Count == 0) return;
            await _repo.AddScoresAsync(payload, ct);
        }

        //Gets a user's rate summary
        public async Task<RatingSummaryDto> GetSummaryAsync(int userId, CancellationToken ct = default)
        {
            var s = await _repo.GetSummaryAsync(userId, ct);
            return s.HasValue
                ? new RatingSummaryDto { Average = s.Value.average, Count = s.Value.count }
                : new RatingSummaryDto { Average = 0, Count = 0 };
        }

        //Checks that the score is valid
        private static void ValidateScore(byte score)
        {
            if (score < 1 || score > 5)
                throw new ArgumentOutOfRangeException(nameof(score), "Score must be 1..5.");
        }
    }
}
