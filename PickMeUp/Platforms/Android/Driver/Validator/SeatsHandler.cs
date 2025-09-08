using System.Globalization;

namespace PickMeUp.Platforms.Android.Driver
{
    //Checks that seats is a positive integer and between 1-10
    public sealed class SeatsHandler : ValidationHandler
    {
        public override async Task<ValidationResult> HandleAsync(ValidationContext ctx)
        {
            if (!int.TryParse(ctx.SeatsText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int seats) || seats <= 0 || seats > 10)
                return ValidationResult.Fail("Seats must be a positive integer.");
            ctx.Seats = seats;
            return await base.HandleAsync(ctx);
        }
    }
}
