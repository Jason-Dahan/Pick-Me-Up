using PickMeUp.Shared.Models;

namespace PickMeUp.Backend.Repositories.Interfaces
{
    public interface IProfileRepository
    {
        Task<Profile?> GetByUserIdAsync(int userId, CancellationToken ct = default);

        Task<Profile?> GetViewByUserIdAsync(int userId, CancellationToken ct = default);

        Task AddAsync(Profile profile, CancellationToken ct = default);
        Task UpdateAsync(Profile profile, CancellationToken ct = default);
    }
}
