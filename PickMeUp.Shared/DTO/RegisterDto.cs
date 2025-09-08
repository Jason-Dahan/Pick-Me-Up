namespace PickMeUp.Shared.DTO
{
    public class RegisterDto
    {
        public string FullName { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string NationalId { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public bool IdScanAccepted { get; set; }
        public bool LicenseScanAccepted { get; set; }
        public string? ProfilePhotoUrl { get; set; }
    }

}
