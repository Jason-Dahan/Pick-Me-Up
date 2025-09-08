using PickMeUp.Shared.Models;

namespace PickMeUp.Backend.Repositories.Interfaces
{
    public interface IVehicleRepository
    {
        Task<List<Vehicle>> GetByUserAsync(int userId, CancellationToken ct = default);
        Task AddAsync(Vehicle v, CancellationToken ct = default);
        Task<Vehicle?> GetByIdForUserAsync(int vehicleId, int userId, CancellationToken ct = default);
        Task RemoveAsync(Vehicle v, CancellationToken ct = default);
    }
}
