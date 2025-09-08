using PickMeUp.Backend.Repositories.Interfaces;
using PickMeUp.Backend.Services.Interfaces;
using PickMeUp.Shared.DTO;
using PickMeUp.Shared.Models;

namespace PickMeUp.Backend.Services
{
    public sealed class VehicleService : IVehicleService
    {
        private readonly IVehicleRepository _vehicles;

        public VehicleService(IVehicleRepository vehicles)
        {
            _vehicles = vehicles;
        }

        //Gets a user's vehicle list
        public async Task<List<VehicleDto>> GetByUserAsync(int userId, CancellationToken ct = default)
        {
            var list = await _vehicles.GetByUserAsync(userId);

            return list.Select(v => new VehicleDto
            {
                Id = v.VehicleId,
                Make = v.Make,
                Model = v.Model,
                Color = v.Color,
                LicensePlate = v.LicensePlate,
            }).ToList();
        }

        //Adds a vehicle to the user's vehicle list
        public async Task<int> AddAsync(int userId, VehicleDto dto, CancellationToken ct = default)
        {

            var entity = new Vehicle
            {
                UserId = userId,
                Make = dto.Make?.Trim() ?? "",
                Model = dto.Model?.Trim() ?? "",
                Color = dto.Color?.Trim() ?? "",
                LicensePlate = dto.LicensePlate?.Trim() ?? "",
            };
            await _vehicles.AddAsync(entity);
            return entity.VehicleId;
        }

        //Removes the vehicle from the user's vehicle list.
        public async Task RemoveAsync(int userId, int vehicleId, CancellationToken ct = default)
        {
            var v = await _vehicles.GetByIdForUserAsync(vehicleId, userId)
                    ?? throw new KeyNotFoundException("Vehicle not found or not yours.");
            await _vehicles.RemoveAsync(v);
        }
    }
}
