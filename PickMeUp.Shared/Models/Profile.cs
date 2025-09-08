namespace PickMeUp.Shared.Models
{
    public class Profile
    {
        public int UserId { get; set; }

        public string FullName { get; set; } = null!;
        public string? ProfilePhotoUrl { get; set; }

        public bool IdScanAccepted { get; set; }
        public bool LicenseScanAccepted { get; set; }

        public List<Vehicle> Vehicles { get; set; } = new();

        public User User { get; set; } = null!;
    }
}
