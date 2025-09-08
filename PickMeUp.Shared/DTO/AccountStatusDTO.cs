namespace PickMeUp.Shared.DTO
{
    public class AccountStatusDto
    {
        public DateTime? BannedUntilUtc { get; set; }
        public int Strikes { get; set; }
        public int DecayedThisCheck { get; set; }
        public int? DaysRemaining { get; set; }
    }
}
