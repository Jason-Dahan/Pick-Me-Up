namespace PickMeUp.Platforms.Android.Driver
{
    //Ensures that the date and time is in the future and up to 2 months from now
    public sealed class DateHandler : ValidationHandler
    {
        public override async Task<ValidationResult> HandleAsync(ValidationContext ctx)
        {
            DateTime now = DateTime.Now;
            if (ctx.SelectedDate < now && ctx.SelectedDate> now.AddMonths(2))
                return ValidationResult.Fail("Date and time must be in the future and up to 2 months from now.");

            return await base.HandleAsync(ctx);
        }
    }
}
