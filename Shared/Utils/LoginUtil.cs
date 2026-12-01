using DCSSMeetingScheduler.Shared;

namespace DCSSMeetingScheduler;

public class LoginUtils
{
    public static bool ValidateEmail(string email)
    {
        try
        {
            ValidationUtil.ValidateEmail(email);
            return true;
        }
        catch (ValidationException)
        {
            return false;
        }
    }

    public static bool ValidatePassword(string password)
    {
        try
        {
            ValidationUtil.ValidatePassword(password, "Password", isNew: true);
            return true;
        }
        catch (ValidationException)
        {
            return false;
        }
    }
}
