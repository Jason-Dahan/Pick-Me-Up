namespace PickMeUp.Platforms.Android.Driver
{
    //Checks that the destination is not empty and is a valid location in Google Maps
    public sealed class DestinationHandler : ValidationHandler
    {
        public override async Task<ValidationResult> HandleAsync(ValidationContext ctx)
        {
            if (string.IsNullOrWhiteSpace(ctx.Destination))
                return ValidationResult.Fail("Destination cannot be empty.");

            var dest = ctx.Destination.Trim();
            if (!await ctx.MapsService.IsValidLocationAsync(dest))
                return ValidationResult.Fail("Destination is not valid in Google Maps.");

            return await base.HandleAsync(ctx);
        }
    }
}
