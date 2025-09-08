namespace PickMeUp.Shared.Models
{
    public sealed class DriveListRow
    {
        public int Id { get; init; }
        public int DriverId { get; init; }
        public string StartLocation { get; init; } = "";
        public string Destination { get; init; } = "";
        public DateTime DepartureTimeUtc { get; init; }
        public decimal Toll { get; init; }
        public string? EncodedPolyline { get; init; }

        public string DriverFullName { get; init; } = "";
        public string? DriverProfilePhotoUrl { get; init; }
        public string VehicleMake { get; init; } = "";
        public string VehicleModel { get; init; } = "";
        public string VehicleColor { get; init; } = "";
        public string VehicleLicensePlate { get; init; } = "";

        public decimal DriverAvg { get; init; }
        public int DriverCount { get; init; }

        public DateTime? DriverBannedUntilUtc { get; init; }
    }

}
