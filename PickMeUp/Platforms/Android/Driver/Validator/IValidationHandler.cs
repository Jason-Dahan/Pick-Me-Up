namespace PickMeUp.Platforms.Android.Driver
{
    public interface IValidationHandler
    {
        IValidationHandler SetNext(IValidationHandler next);
        Task<ValidationResult> HandleAsync(ValidationContext context);
    }

    public abstract class ValidationHandler : IValidationHandler
    {
        private IValidationHandler? _next;

        public IValidationHandler SetNext(IValidationHandler next)
        {
            _next = next;
            return next;
        }

        public virtual async Task<ValidationResult> HandleAsync(ValidationContext context)
        {
            // Default behavior: delegate to next if present; otherwise succeed.
            if (_next is null) return ValidationResult.Ok(context);
            return await _next.HandleAsync(context);
        }
    }
}
