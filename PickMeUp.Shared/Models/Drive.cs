namespace PickMeUp.Shared.Models
{
    public class Drive
    {
        public int Id { get; set; }
        public int DriverId { get; set; }

        public string StartLocation { get; set; } = string.Empty;
        public string Destination { get; set; } = string.Empty;

        public DateTime DepartureTimeUtc { get; set; }

        public int Seats { get; set; }
        public decimal Toll { get; set; }
        public string? EncodedPolyline { get; set; }

        public int? VehicleId { get; set; }

        // Navs
        public User Driver { get; set; } = null!;
        public Vehicle? Vehicle { get; set; }
        public ICollection<RideParticipant> Participants { get; set; } = new List<RideParticipant>();
    }
}
