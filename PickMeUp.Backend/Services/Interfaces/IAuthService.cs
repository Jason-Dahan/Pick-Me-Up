using PickMeUp.Shared.DTO;
using PickMeUp.Shared.Models;

namespace PickMeUp.Backend.Services.Interfaces
{
    public interface IAuthService
    {
        Task<(string Token, int UserId)> RegisterAsync(RegisterDto dto, CancellationToken ct = default);
        Task<(bool Success, string Message, string? Token, int UserId)> LoginAsync(LoginDto dto, CancellationToken ct = default);
        Task<User?> GetUserByIdAsync(int id, CancellationToken ct = default);
    }
}
