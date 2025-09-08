namespace PickMeUp.Shared.Models
{
    public class Vehicle
    {
        public int VehicleId { get; set; }
        public int UserId { get; set; }

        public string Make { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public string LicensePlate { get; set; } = string.Empty;

        public User User { get; set; } = null!;
    }
}
