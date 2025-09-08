using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PickMeUp.Backend.Data;
using PickMeUp.Backend.Repositories.Interfaces;
using PickMeUp.Backend.Services.Interfaces;
using PickMeUp.Backend.Utilities;
using PickMeUp.Shared.DTO;
using PickMeUp.Shared.Models;

namespace PickMeUp.Backend.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepository;
        private readonly IProfileRepository _profileRepository;
        private readonly PasswordHasher<User> _passwordHasher;
        private readonly EncryptionUtility _encryptionUtility;
        private readonly IConfiguration _config;
        private readonly ApplicationDbContext _db;
        private readonly IAccountService _account;

        public AuthService(
            IUserRepository userRepository,
            IProfileRepository profileRepository,
            IConfiguration config,
            EncryptionUtility encryptionUtility,
            ApplicationDbContext db,
            IAccountService account)
        {
            _userRepository = userRepository;
            _profileRepository = profileRepository;
            _passwordHasher = new PasswordHasher<User>();
            _config = config;
            _encryptionUtility = encryptionUtility;
            _db = db;
            _account = account;
        }

        // Registers and returns JWT token (so controller can return token + userId)
        public async Task<(string Token, int UserId)> RegisterAsync(RegisterDto dto, CancellationToken ct = default)
        {
            if (!dto.IdScanAccepted)
                throw new ArgumentException("ID scan must be accepted before signup.");

            var existingUser = await _userRepository.GetByPhoneNumberAsync(dto.PhoneNumber);
            if (existingUser != null)
                throw new ArgumentException("A user with this phone number already exists.");

            var encryptedIdBytes = Encoding.UTF8.GetBytes(_encryptionUtility.Encrypt(dto.NationalId));

            var user = new User
            {
                PhoneNumber = dto.PhoneNumber,
                CreatedAt = DateTime.UtcNow,
                EncryptedId = encryptedIdBytes,
                BannedUntilUtc = null
            };
            var hashed = _passwordHasher.HashPassword(user, dto.Password);
            user.PasswordHash = Encoding.UTF8.GetBytes(hashed);

            await using var tx = await _db.Database.BeginTransactionAsync(ct);

            try
            {
                // STEP 1: save user to get Id
                await _userRepository.AddAsync(user);
                DebugState("After AddAsync(user)", user, _db);

                await _db.SaveChangesAsync(ct);
                DebugState("After SaveChanges(user)", user, _db);

                // STEP 2: create profile with that Id
                var profile = new Profile
                {
                    UserId = user.Id,
                    FullName = dto.FullName,
                    IdScanAccepted = dto.IdScanAccepted,
                    LicenseScanAccepted = dto.LicenseScanAccepted,
                    ProfilePhotoUrl = dto.ProfilePhotoUrl
                };

                await _profileRepository.AddAsync(profile);
                DebugState("After AddAsync(profile)", profile, _db);

                await _db.SaveChangesAsync(ct);
                DebugState("After SaveChanges(profile)", profile, _db);

                await tx.CommitAsync(ct);

                var token = GenerateJwtToken(user);
                return (token, user.Id);
            }
            catch (DbUpdateException ex)
            {
                var msg = ex.InnerException?.Message ?? ex.Message;
                Console.WriteLine("DB ERROR: " + msg);
                foreach (var e in ex.Entries)
                {
                    Console.WriteLine($"Entity {e.Entity.GetType().Name} state {e.State}");
                }
                throw;
            }
        }

        private static void DebugState(string label, object entity, DbContext db)
        {
            var entry = db.Entry(entity);
            Console.WriteLine($"[{label}] {entity.GetType().Name} state = {entry.State}");
        }

        //Logs a user in
        public async Task<(bool Success, string Message, string? Token, int UserId)> LoginAsync(LoginDto dto, CancellationToken ct = default)
        {
            var user = await _userRepository.GetByPhoneNumberAsync(dto.PhoneNumber);
            if (user == null) return (false, "Invalid phone number or password.", string.Empty, 0);

            var storedHash = Encoding.UTF8.GetString(user.PasswordHash);
            var result = _passwordHasher.VerifyHashedPassword(user, storedHash, dto.Password);
            if (result != PasswordVerificationResult.Success)
                return (false, "Invalid phone number or password.", string.Empty, 0);

            await _account.RemoveStrikesAsync(user.Id);
            var status = await _account.GetStatusAsync(user.Id, applyDecay: true);
            if (status.BannedUntilUtc<=DateTime.UtcNow)
                return (false, $"Account is banned until {status.BannedUntilUtc:yyyy-MM-dd HH:mm 'UTC'}.", string.Empty, 0);

            var token = GenerateJwtToken(user);
            return (true, "Login successful.", token, user.Id);
        }

        //Gets user through his id
        public async Task<User?> GetUserByIdAsync(int id, CancellationToken ct = default)
        {
            if (id <= 0) return null;
            return await _userRepository.GetByIdAsync(id);
        }

        private string GenerateJwtToken(User user)
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString())
            };

            var keyString = _config["Jwt:Key"]
    ?? throw new InvalidOperationException("Missing configuration: Jwt:Key");

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(keyString));

            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddDays(7),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
