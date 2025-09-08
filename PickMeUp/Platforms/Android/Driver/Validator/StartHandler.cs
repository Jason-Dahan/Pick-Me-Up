namespace PickMeUp.Platforms.Android.Driver
{
    //Checks that the start location is legal if typed and if not then uses the curret location
    public sealed class StartHandler : ValidationHandler
    {
        public override async Task<ValidationResult> HandleAsync(ValidationContext ctx)
        {

                if (string.IsNullOrWhiteSpace(ctx.StartInput))
                    return ValidationResult.Fail("Start location is required.");

                var start = ctx.StartInput.Trim();
                if (!await ctx.MapsService.IsValidLocationAsync(start))
                    return ValidationResult.Fail("Start location is not valid in Google Maps.");
                ctx.ResolvedStart = start;

            return await base.HandleAsync(ctx);
        }
    }
}
