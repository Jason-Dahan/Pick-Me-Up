using PickMeUp.Shared.DTO;

namespace PickMeUp.Backend.Services.Interfaces
{
    public interface IProfileService
    {
        Task<ProfileDto> GetByUserIdAsync(int userId, CancellationToken ct = default);
        Task<ProfileDto> GetPublicAsync(int userId, CancellationToken ct = default);
        Task UpdateProfileAsync(int userId, UpdateProfileRequest req, CancellationToken ct = default);
    }
}
