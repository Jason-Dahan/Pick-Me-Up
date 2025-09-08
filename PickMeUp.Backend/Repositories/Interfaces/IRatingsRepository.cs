namespace PickMeUp.Backend.Repositories.Interfaces
{
    public interface IRatingsRepository
    {
        Task AddScoreAsync(int userId, byte score, CancellationToken ct = default);

        Task AddScoresAsync(IEnumerable<(int userId, byte score)> scores, CancellationToken ct = default);

        Task<(decimal average, int count)?> GetSummaryAsync(int userId, CancellationToken ct = default);
    }
}
