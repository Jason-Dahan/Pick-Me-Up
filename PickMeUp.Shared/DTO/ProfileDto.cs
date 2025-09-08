namespace PickMeUp.Shared.DTO
{
    public class ProfileDto
    {
        public int UserId { get; set; }

        public string FullName { get; set; } = string.Empty;
        public string? ProfilePhotoUrl { get; set; }

        public bool IdScanAccepted { get; set; }
        public bool LicenseScanAccepted { get; set; }
        public decimal Rating { get; set; }
        public int RatingCount { get; set; }
        public int StrikeCount { get; set; }
        public List<VehicleDto> Vehicles { get; set; } = new();
    }
}
