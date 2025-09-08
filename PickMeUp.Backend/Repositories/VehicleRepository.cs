using Microsoft.EntityFrameworkCore;
using PickMeUp.Backend.Data;
using PickMeUp.Backend.Repositories.Interfaces;
using PickMeUp.Shared.Models;

namespace PickMeUp.Backend.Repositories
{
    public class VehicleRepository : IVehicleRepository
    {
        private readonly ApplicationDbContext _context;
        public VehicleRepository(ApplicationDbContext context) => _context = context;

        //Retrieves a user's vehicle list
        public Task<List<Vehicle>> GetByUserAsync(int userId, CancellationToken ct = default) =>
            _context.Vehicles
                .Where(v => v.UserId == userId)
                .OrderByDescending(v => v.Make)
                .ThenBy(v => v.Model)
                .ToListAsync();

        //Adds a vehicle to the db
        public async Task AddAsync(Vehicle v, CancellationToken ct = default)
        {
            _context.Vehicles.Add(v);
            await _context.SaveChangesAsync();
        }

        //Gets a vehicle of a user
        public Task<Vehicle?> GetByIdForUserAsync(int vehicleId, int userId, CancellationToken ct = default) =>
            _context.Vehicles.SingleOrDefaultAsync(v => v.VehicleId == vehicleId && v.UserId == userId);

        //Removes vehicle from db
        public async Task RemoveAsync(Vehicle v, CancellationToken ct = default)
        {
            _context.Vehicles.Remove(v);
            await _context.SaveChangesAsync();
        }
    }
}
