using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PickMeUp.Backend.Data;
using PickMeUp.Backend.Repositories.Interfaces;

namespace PickMeUp.Backend.Repositories
{
    public sealed class RatingsRepository : IRatingsRepository
    {
        private readonly ApplicationDbContext _db;
        public RatingsRepository(ApplicationDbContext db) => _db = db;

        //Adds score to the user's rating
        public async Task AddScoreAsync(int userId, byte score, CancellationToken ct = default)
        {
            await _db.Database.ExecuteSqlRawAsync(
                "EXEC dbo.Ratings_Add @UserId, @Score",
                new[]
                {
                    new SqlParameter("@UserId", userId),
                    new SqlParameter("@Score", score)
                },
                ct);
        }

        //Adds a group of scores to the user's rating
        public async Task AddScoresAsync(IEnumerable<(int userId, byte score)> scores, CancellationToken ct = default)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            foreach (var (userId, score) in scores)
            {
                await _db.Database.ExecuteSqlRawAsync(
                    "EXEC dbo.Ratings_Add @UserId, @Score",
                    new[]
                    {
                        new SqlParameter("@UserId", userId),
                        new SqlParameter("@Score", score)
                    },
                    ct);
            }
            await tx.CommitAsync(ct);
        }

        //Gets a summary of the user's rating(for stars)
        public async Task<(decimal average, int count)?> GetSummaryAsync(int userId, CancellationToken ct = default)
        {
            var row = await _db.Ratings
                .AsNoTracking()
                .Where(r => r.UserId == userId)
                .Select(r => new
                {
                    Avg = r.AvgRating,
                    Cnt = r.RatingCount
                })
                .FirstOrDefaultAsync(ct);

            if (row is null)
                return null; // no record yet for this user

            var avg = row.Avg ?? 0m;
            var cnt = row.Cnt;

            return (avg, cnt);
        }

    }
}
