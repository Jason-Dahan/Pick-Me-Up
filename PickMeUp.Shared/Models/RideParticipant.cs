namespace PickMeUp.Shared.Models
{
    public class RideParticipant
    {
        public int Id { get; set; }
        public int DriveId { get; set; }
        public Drive Drive { get; set; } = null!;
        public int UserId { get; set; }
        public User User { get; set; } = null!;
    }
}
