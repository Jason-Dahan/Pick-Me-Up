using PickMeUp.Shared.DTO;

namespace PickMeUp.Backend.Services.Interfaces
{
    // IAccountService.cs
    public interface IAccountService
    {
        Task AddStrikeAsync(int userId,CancellationToken ct = default);
        Task<int> RemoveStrikesAsync(int userId, CancellationToken ct = default); 
        Task<bool> IsBannedAsync(int userId, CancellationToken ct = default);
        Task<DateTime?> GetBanEndDateAsync(int userId, CancellationToken ct = default);

        Task<AccountStatusDto> GetStatusAsync(int userId, bool applyDecay = true, CancellationToken ct = default);

    }

}
