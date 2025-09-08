namespace PickMeUp.Shared.Validation;

public static class RegChecker
{
    //Valid Israeli Phone Number Format
    public static bool ValidIsraeliFormat(string phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
            return false;

        // Remove spaces and dashes
        phoneNumber = phoneNumber.Replace(" ", "").Replace("-", "");

        // Israeli formats: 05XXXXXXXX or +9725XXXXXXX
        var pattern = @"^(?:05\d{8}|\+9725\d{8})$";
        return System.Text.RegularExpressions.Regex.IsMatch(phoneNumber, pattern);
    }

    //Valid Password Format
    public static bool IsValidPassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
            return false;

        // Allow letters, numbers, and specific special characters
        var pattern = @"^[A-Za-z0-9@#$%^&*!_-]{6,20}$"; // 6–20 characters
        return System.Text.RegularExpressions.Regex.IsMatch(password, pattern);
    }

}
