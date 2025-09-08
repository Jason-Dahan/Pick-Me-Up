using PickMeUp.Shared.DTO;

namespace PickMeUp.Backend.Services.Interfaces
{
    public interface IVehicleService
    {
        Task<List<VehicleDto>> GetByUserAsync(int userId, CancellationToken ct = default);
        Task<int> AddAsync(int userId, VehicleDto dto, CancellationToken ct = default);
        Task RemoveAsync(int userId, int vehicleId, CancellationToken ct = default);
    }
}
