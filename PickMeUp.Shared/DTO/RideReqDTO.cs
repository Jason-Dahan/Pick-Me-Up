namespace PickMeUp.Shared.DTO
{
    public class RideReqDTO
    {
        public int HitchhikerUserId { get; set; }
        public int DriveId { get; set; }
        public string? FullName { get; set; }
        public string? ProfilePhotoUrl { get; set; }
        public double Rating { get; set; }
        public string? Origin { get; set; }
        public string? Destination { get; set; }
    }
}
