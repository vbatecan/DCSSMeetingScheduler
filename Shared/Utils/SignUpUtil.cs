using DCSSMeetingScheduler.Shared;

namespace DCSSMeetingScheduler;

public class SignUpUtil
{
    public static string ValidateSignUp(string firstName, string lastName, string email, string role,
        string programOrDept, string password, string confirmPassword)
    {
        try
        {
            AccountValidation.ValidateRegistration(firstName, lastName, email, role, "", programOrDept, password, confirmPassword);
            return string.Empty;
        }
        catch (ValidationException ex)
        {
            return ex.Message;
        }
    }

    public static string ValidateSignUpForm(string firstName, string lastName, string email, string role,
        string programOrDept, string password, string confirmPassword)
    {
        return ValidateSignUp(firstName, lastName, email, role, programOrDept, password, confirmPassword);
    }

    public static string ValidateSignUpForm(User user)
    {
        if (user == null)
        {
            return "Enter the account details and try again.";
        }

        try
        {
            AccountValidation.ValidateRegistration(user.FirstName, user.LastName, user.UeEmail, user.Role.ToString(),
                user.IdNumber, user.ProgramOrDept, user.UserPassword, user.UserPassword);
            return string.Empty;
        }
        catch (ValidationException ex)
        {
            return ex.Message;
        }
    }
}
