namespace PickMeUp.Shared.DTO
{
    public sealed class UpdateProfileRequest
    {
        public string? FullName { get; set; }
        public string? ProfilePhotoUrl { get; set; }
        public bool? IdScanAccepted { get; set; }
        public bool? LicenseScanAccepted { get; set; }
    }
}
