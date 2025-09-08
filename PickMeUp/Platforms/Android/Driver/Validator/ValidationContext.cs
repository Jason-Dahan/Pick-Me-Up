using PickMeUp.Platforms.Android.Api;
using PickMeUp.Platforms.Android.GoogleServices;

namespace PickMeUp.Platforms.Android.Driver
{
    public sealed class ValidationContext
    {
        public string StartInput { get; init; } = "";
        public string Destination { get; init; } = "";
        public DateTime SelectedDate { get; init; }
        public GoogleApi MapsService { get; init; } = new();
        public string? ResolvedStart { get; set; }
        public int Seats { get; set; }
        public decimal Toll { get; set; }

        public string? SeatsText { get; set; }

        public string? TollText { get; set; }
    }
}
