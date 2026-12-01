namespace DCSSMeetingScheduler.Shared;

public static class AccountValidation
{
    public static void ValidateRegistration(string firstName, string lastName, string email,
        string role, string idNumber, string program, string password, string confirmation)
    {
        ValidationUtil.ValidateText(firstName, "First name", 50);
        ValidationUtil.ValidateText(lastName, "Last name", 50);
        ValidationUtil.ValidateEmail(email);
        ValidationUtil.ValidateChoice(role, "role", ["Student", "Faculty"]);
        ValidationUtil.ValidateText(idNumber, "ID number", 20, required: false);
        ValidationUtil.ValidateChoice(program, "program or department", ["BSIT", "BSCS", "DCSS"]);
        ValidateRegistrationPassword(password);
        ValidateConfirmation(password, confirmation);
    }

    public static string ValidateRegistrationPassword(string password)
    {
        ValidationUtil.ValidatePassword(password, "Password");
        if (password.Length < 8 || string.IsNullOrWhiteSpace(password))
            throw new ValidationException("Use at least 8 characters for your password, including a character other than a space.");
        return password;
    }

    public static void ValidateConfirmation(string password, string confirm)
    {
        if (confirm.Length == 0)
            throw new ValidationException("Type your password again in the confirmation field.");
        if (password != confirm)
            throw new ValidationException("The passwords do not match. Re-enter the confirmation.");
    }

    public static void ValidatePasswordChange(string current, string password, string confirm)
    {
        ValidationUtil.ValidatePassword(current, "Current password");
        ValidationUtil.ValidatePassword(password, "New password", isNew: true);
        if (password == current)
            throw new ValidationException("Choose a new password different from your current password.");
        ValidateConfirmation(password, confirm);
    }
}
