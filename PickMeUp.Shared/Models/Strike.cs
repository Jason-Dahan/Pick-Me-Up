namespace PickMeUp.Shared.Models
{
    public class Strike
    {
        public int UserId { get; set; }
        public int StrikeCount { get; set; }
        public DateTime? LastStrikeUtc { get; set; }
        public DateTime? ForgivenessDate { get; set; }

        public User User { get; set; } = null!;
    }
}
