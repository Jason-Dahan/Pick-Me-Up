namespace PickMeUp.Shared.Models
{
    public class Rating
    {
        public int UserId { get; set; }
        public int RatingCount { get; set; }
        public int RatingSum { get; set; }
        public decimal? AvgRating { get; private set; } //Computed in DB

        public User User { get; set; } = null!;
    }
}
