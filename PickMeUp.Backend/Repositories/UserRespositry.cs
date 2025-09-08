using Microsoft.EntityFrameworkCore;
using PickMeUp.Backend.Data;
using PickMeUp.Backend.Repositories.Interfaces;
using PickMeUp.Shared.Models;

namespace PickMeUp.Backend.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly ApplicationDbContext _context;
        public UserRepository(ApplicationDbContext context) => _context = context;

        //Gets phone number of a user
        public Task<User?> GetByPhoneNumberAsync(string phoneNumber, CancellationToken ct = default) =>
            _context.Users.SingleOrDefaultAsync(u => u.PhoneNumber == phoneNumber);

        //Gets id of a user
        public Task<User?> GetByIdAsync(int id, CancellationToken ct = default) =>
            _context.Users.SingleOrDefaultAsync(u => u.Id == id);

        //Adds a user to the db
        public async Task AddAsync(User user, CancellationToken ct = default)
        {
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
        }

        //Updates a user
        public async Task UpdateAsync(User user, CancellationToken ct = default)
        {
            _context.Users.Update(user);
            await _context.SaveChangesAsync();
        }
    }
}
