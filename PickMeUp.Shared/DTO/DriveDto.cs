namespace PickMeUp.Shared.DTO
{
    public class DriveDto
    {
        public int Id { get; set; }
        public int DriverId { get; set; }
        public string StartLocation { get; set; } = string.Empty;
        public string Destination { get; set; } = string.Empty;
        public DateTime DepartureTimeUtc { get; set; }
        public decimal Toll { get; set; }

        public int Seats { get; set; }
        public string DriverFullName { get; set; } = string.Empty;
        public decimal DriverRating { get; set; }

        public int DriverRatingCount { get; set; }

        public string DriverProfilePhotoUrl { get; set; } = string.Empty;

        public string EncodedPolyline { get; set; } = string.Empty;
        public int VehicleId { get; set; }
        public string VehicleMake { get; set; } = string.Empty;
        public string VehicleModel { get; set; } = string.Empty;
        public string VehicleColor { get; set; } = string.Empty;
        public string VehicleLicensePlate { get; set; } = string.Empty;

        public string PickupEtaDisplay { get; set; } = string.Empty;
    }
}
