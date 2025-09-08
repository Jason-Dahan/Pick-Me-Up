namespace PickMeUp.Shared.Validation.Login
{
    using PickMeUp.Shared.Validation;

    public record LoginInput(string Phone, string Password);

    // Strategy: swap phone formats per region if needed
    public interface IPhoneFormatStrategy 
    { 
        bool IsValid(string phone);
    }

    //Strategy 1: Israeli phone number format
    public sealed class IsraelPhoneStrategy : IPhoneFormatStrategy
    {
        public bool IsValid(string phone) => RegChecker.ValidIsraeliFormat(phone);
    }

    // Chain Nodes:

    //Checks that non of the fields are empty
    public sealed class NotEmptyHandler : ValidationHandler<LoginInput>
    {
        protected override string? Validate(LoginInput v) =>
            string.IsNullOrWhiteSpace(v.Phone) || string.IsNullOrWhiteSpace(v.Password)
                ? "Please enter phone and password."
                : null;
    }

    //Checks the format of the cellphone number entered
    public sealed class PhoneFormatHandler(IPhoneFormatStrategy strategy)
    : ValidationHandler<LoginInput>
    {
        protected override string? Validate(LoginInput v) =>
            strategy.IsValid(v.Phone) ? null : "Invalid phone number format.";
    }


    //Checks that the password is an acceptable format
    public sealed class PasswordPolicyHandler : ValidationHandler<LoginInput>
    {
        protected override string? Validate(LoginInput v) =>
            RegChecker.IsValidPassword(v.Password)
                ? null : "Password must be 6–20 characters and contain only letters, numbers, and safe symbols.";
    }
}
