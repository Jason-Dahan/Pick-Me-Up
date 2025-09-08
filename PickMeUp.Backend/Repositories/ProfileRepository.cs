using PickMeUp.Backend.Data;
using PickMeUp.Shared.Models;
using PickMeUp.Backend.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace PickMeUp.Backend.Repositories
{
    public class ProfileRepository : IProfileRepository
    {
        private readonly ApplicationDbContext _context;
        public ProfileRepository(ApplicationDbContext context) => _context = context;

        //Gets profile of a user
        public Task<Profile?> GetByUserIdAsync(int userId, CancellationToken ct = default) =>
            _context.Profiles
                .Include(p => p.Vehicles)
                .SingleOrDefaultAsync(p => p.UserId == userId);

        //Gets a view of a profile - for future use
        public Task<Profile?> GetViewByUserIdAsync(int userId, CancellationToken ct = default) =>
            _context.Profiles
                .AsNoTracking()
                .Include(p => p.Vehicles)
                .SingleOrDefaultAsync(p => p.UserId == userId);

        //Adds profile to the db
        public async Task AddAsync(Profile profile, CancellationToken ct = default)
        {
            _context.Profiles.Add(profile);
            await _context.SaveChangesAsync();
        }

        //Updates a profile in the db
        public async Task UpdateAsync(Profile profile, CancellationToken ct = default)
        {
            _context.Profiles.Update(profile);
            await _context.SaveChangesAsync();
        }
    }
}
