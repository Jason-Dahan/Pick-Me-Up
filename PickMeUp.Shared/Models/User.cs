namespace PickMeUp.Shared.Models
{
    public class User
    {
        public int Id { get; set; }

        public string PhoneNumber { get; set; } = null!;
        public byte[] PasswordHash { get; set; } = null!;  
        public DateTime CreatedAt { get; set; }
        public byte[]? EncryptedId { get; set; }

        public DateTime? BannedUntilUtc { get; set; }
        public Profile? Profile { get; set; }
        public Strike? Strike { get; set; }
        public Rating? Rating { get; set; }
        public ICollection<Drive> Drives { get; set; } = new List<Drive>();
        public ICollection<RideParticipant> RideParticipations { get; set; } = new List<RideParticipant>();
        public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
    }
}
