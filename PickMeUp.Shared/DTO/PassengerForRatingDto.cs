namespace PickMeUp.Shared.DTO
{
    public class PassengerForRatingDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string ProfilePhotoUrl { get; set; } = string.Empty;
        public double CurrentRating { get; set; }
    }
}
