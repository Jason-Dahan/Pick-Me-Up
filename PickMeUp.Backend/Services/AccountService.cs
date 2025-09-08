using Microsoft.EntityFrameworkCore;
using PickMeUp.Backend.Data;
using PickMeUp.Shared.DTO;
using PickMeUp.Shared.Models;
using PickMeUp.Backend.Services.Interfaces;

namespace PickMeUp.Backend.Services
{

    public sealed class AccountService: IAccountService
    {
        private readonly ApplicationDbContext _db;
        public AccountService(ApplicationDbContext db) => _db = db;

        // Ban starts at 3 total strikes
        // After 30 days without receiving a strike, a strike is removed
        private const int BanBaseStrikes = 2;
        private const int DaysPerStrike = 3;
        private static readonly TimeSpan _decayPeriod = TimeSpan.FromDays(30);

        //Adds a strike and recalculates ban.
        public async Task AddStrikeAsync(int userId, CancellationToken ct = default)
        {
            var now = DateTime.UtcNow;

            var user = await _db.Users.SingleAsync(u => u.Id == userId);
            var s = await _db.Strikes.SingleOrDefaultAsync(x => x.UserId == userId);

            if (s is null) //If row in db doesn't exist create it
            {
                s = new Strike
                {
                    UserId = userId,
                    StrikeCount = 1,
                    LastStrikeUtc = now,
                    // Got a strike so the count for 30 days forgiveness starts now
                    ForgivenessDate = now
                };
                _db.Strikes.Add(s);
            }
            else //If row in db does exist change it
            {
                s.StrikeCount += 1;
                s.LastStrikeUtc = now;
                s.ForgivenessDate = now;
            }

            ApplyBan(s, user, now);
            await _db.SaveChangesAsync();
        }

        // Removes strikes earned to decay: 1 strike per full 30-day block since last baseline.
        // Baseline: Strikes.ForgivenessDate (or LastStrikeUtc if null).
        // Returns number of strikes removed (0 if none).
        public async Task<int> RemoveStrikesAsync(int userId, CancellationToken ct = default)
        {
            var now = DateTime.UtcNow;
            var s = await _db.Strikes.SingleOrDefaultAsync(x => x.UserId == userId);
            if (s is null || s.StrikeCount <= 0)
                return 0;

            var baseline = s.ForgivenessDate ?? s.LastStrikeUtc ?? now;
            var blocks = (int)((now - baseline).Ticks / _decayPeriod.Ticks); //This will tell us how many 30 day periods have passed since 30 day strike
            if (blocks <= 0)
                return 0;

            var toRemove = Math.Min(blocks, s.StrikeCount);
            s.StrikeCount -= toRemove;

            // advance baseline exactly by consumed blocks
            s.ForgivenessDate = baseline.AddTicks(_decayPeriod.Ticks * blocks); //Makes the forgiveness date the date when received last decay.

            var user = await _db.Users.SingleAsync(u => u.Id == userId);

            await _db.SaveChangesAsync();
            return toRemove;
        }

        //Returns true if currently banned (now <= Users.BannedUntilUtc)
        public async Task<bool> IsBannedAsync(int userId, CancellationToken ct = default)
        {
            var u = await _db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == userId);
            return u.BannedUntilUtc > DateTime.UtcNow;
        }

        //Returns ban end time, or null if not banned.
        public async Task<DateTime?> GetBanEndDateAsync(int userId, CancellationToken ct = default)
        {
            var u = await _db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == userId);
            return u?.BannedUntilUtc;
        }

        // Applies ban policy from current strike count:
        // banDays = max(0, (StrikeCount - 2) * 3). Stores on Users.BannedUntilUtc.
        private static void ApplyBan(Strike s, User u, DateTime now)
        {
            var over = s.StrikeCount - BanBaseStrikes;      // e.g., strikes=3 -> over=1
            var banDays = over > 0 ? over * DaysPerStrike : 0;

            u.BannedUntilUtc = banDays > 0
                ? now.AddDays(banDays)
                : (DateTime?)null;
        }

        //Returns current account status.
        public async Task<AccountStatusDto> GetStatusAsync(int userId, bool applyDecay = true, CancellationToken ct = default)
        {
            var decayed = applyDecay ? await RemoveStrikesAsync(userId) : 0; //Checks if any strikes need to be removed

            var u = await _db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == userId);
            var s = await _db.Strikes.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == userId);

            var now = DateTime.UtcNow;
            var isBanned = u?.BannedUntilUtc != null && u.BannedUntilUtc > now;
            int? daysRemaining = isBanned
                ? (int)Math.Ceiling((u!.BannedUntilUtc!.Value - now).TotalDays)
                : (int?)null;

            return new AccountStatusDto
            {
                BannedUntilUtc = u?.BannedUntilUtc,
                Strikes = s?.StrikeCount ?? 0,
                DecayedThisCheck = decayed,
                DaysRemaining = daysRemaining
            };
        }
    }
}
