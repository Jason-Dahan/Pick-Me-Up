using System.Globalization;
using System.Text.RegularExpressions;

namespace PickMeUp.Platforms.Android.Driver
{
    //Checks that the toll is a positive float between 1-1000 and has at most 1 decimal point
    public sealed class TollHandler : ValidationHandler
    {
        private static readonly Regex OneDecimal = new(@"^\d+(\.\d)?$", RegexOptions.Compiled);

        public override async Task<ValidationResult> HandleAsync(ValidationContext ctx)
        {
            if (!double.TryParse(ctx.TollText, NumberStyles.Float, CultureInfo.InvariantCulture, out double toll))
                return ValidationResult.Fail("Invalid toll value.");

            if (toll < 0 || toll >= 1000)
                return ValidationResult.Fail("Invalid toll value.");

            if (!OneDecimal.IsMatch(ctx.TollText.Trim()))
                return ValidationResult.Fail("Invalid toll value.");

            ctx.Toll = (decimal)toll;
            return await base.HandleAsync(ctx);
        }
    }
}
