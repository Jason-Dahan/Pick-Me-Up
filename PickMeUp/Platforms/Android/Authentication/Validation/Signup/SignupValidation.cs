namespace PickMeUp.Shared.Validation.Signup
{
    using PickMeUp.Shared.Validation;

    public record SignupInput(
        string FullName, string Phone, string NationalId,
        string Password, string ConfirmPassword,
        bool IdScanAccepted, bool LicenseScanAccepted
    );

    //Makes sure all the required fields are filled
    public sealed class RequiredFieldsHandler : ValidationHandler<SignupInput>
    {
        protected override string? Validate(SignupInput v) =>
            string.IsNullOrWhiteSpace(v.FullName) ||
            string.IsNullOrWhiteSpace(v.Phone) ||
            string.IsNullOrWhiteSpace(v.NationalId) ||
            string.IsNullOrWhiteSpace(v.Password) ||
            string.IsNullOrWhiteSpace(v.ConfirmPassword)
                ? "Please fill in all required fields."
                : null;
    }

    //Chain Nodes:
    //Checks that the phone number is of the correct format
    public sealed class SignupPhoneHandler : ValidationHandler<SignupInput>
    {
        protected override string? Validate(SignupInput v) =>
            RegChecker.ValidIsraeliFormat(v.Phone) ? null : "Invalid phone number format.";
    }

    //Checks that the password is of the correct format
    public sealed class SignupPasswordPolicyHandler : ValidationHandler<SignupInput>
    {
        protected override string? Validate(SignupInput v) =>
            RegChecker.IsValidPassword(v.Password)
                ? null : "Password must be 6–20 characters and contain only letters, numbers, and safe symbols.";
    }

    //Checks that the passwords match
    public sealed class PasswordsMatchHandler : ValidationHandler<SignupInput>
    {
        protected override string? Validate(SignupInput v) =>
            v.Password == v.ConfirmPassword ? null : "Passwords do not match.";
    }

    //Checks that the ID was scanned
    public sealed class IdScanRequiredHandler : ValidationHandler<SignupInput>
    {
        protected override string? Validate(SignupInput v) =>
            v.IdScanAccepted ? null : "You must scan your ID first.";
    }
}
