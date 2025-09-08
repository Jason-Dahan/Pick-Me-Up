using System;

namespace PickMeUp.Platforms.Android.Driver
{
    //These results are returned in their proper format if valid.
    public class ValidationResult
    {
        public bool IsValid { get; set; }
        public string ErrorMessage { get; set; } = "";
        public string Start { get; set; } = "";
        public int Seats { get; set; }
        public decimal Toll { get; set; }

        public static ValidationResult Ok(ValidationContext ctx) => new()
        {
            IsValid = true,
            Start = ctx.ResolvedStart ?? "",
            Seats = ctx.Seats,
            Toll = ctx.Toll
        };

        public static ValidationResult Fail(string message) => new()
        {
            IsValid = false,
            ErrorMessage = message
        };
    }
}
