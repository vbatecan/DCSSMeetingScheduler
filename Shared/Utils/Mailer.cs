using System;
using System.Net;
using System.Net.Mail;
using System.Text.RegularExpressions;

namespace DCSSMeetingScheduler.Shared
{
    public class MailDeliveryException : Exception
    {
        public MailDeliveryException(string message) : base(message) { }
    }

    public static partial class Mailer
    {
        [GeneratedRegex(@"^\d{6}$")]
        private static partial Regex SixDigitRegex();

        private static (string Username, string AppPassword) GetMailConfig()
        {
            string? envUser = Environment.GetEnvironmentVariable("GMAIL_SMTP_USERNAME");
            string? envPass = Environment.GetEnvironmentVariable("GMAIL_SMTP_APP_PASSWORD");
            string username = string.IsNullOrWhiteSpace(envUser) ? "nytriee@gmail.com" : envUser.Trim();
            string password = string.IsNullOrWhiteSpace(envPass) ? "zpcbqytbezazspgg" : envPass;
            password = Regex.Replace(password, @"\s+", "");
            return (username, password);
        }

        public static void SendVerification(string recipient, string code)
        {
            var (sender, password) = GetMailConfig();
            if (!IsValidEmailAddress(sender) || sender.IndexOfAny(['\r', '\n']) >= 0 || password.Length != 16)
            {
                throw new MailDeliveryException("Email delivery is not configured. Please contact the administrator.");
            }

            if (!IsValidEmailAddress(recipient) || recipient.IndexOfAny(['\r', '\n']) >= 0 || !SixDigitRegex().IsMatch(code))
            {
                throw new MailDeliveryException("Unable to send a verification code to this email address.");
            }

            string body = $"Your DCSS Meeting Scheduler verification code is:\r\n\r\n{code}\r\n\r\n"
                + "This code expires in 10 minutes. Only the most recent code will work.\r\n"
                + "If you did not create an account, you can ignore this email.\r\n";

            try
            {
                using var message = new MailMessage
                {
                    From = new MailAddress(sender, "DCSS Meeting Scheduler"),
                    Subject = "Verify your DCSS email address",
                    Body = body,
                    IsBodyHtml = false,
                };
                message.To.Add(new MailAddress(recipient));

                using var client = new SmtpClient("smtp.gmail.com", 587)
                {
                    EnableSsl = true,
                    DeliveryMethod = SmtpDeliveryMethod.Network,
                    UseDefaultCredentials = false,
                    Credentials = new NetworkCredential(sender, password),
                    Timeout = 25000,
                };
                client.Send(message);
            }
            catch (Exception ex) when (ex is SmtpException or InvalidOperationException or FormatException)
            {
                throw new MailDeliveryException("We could not send your verification email. Please try resending the code shortly. If this continues, contact the administrator.");
            }
        }

        private static bool IsValidEmailAddress(string email)
        {
            try
            {
                var addr = new MailAddress(email);
                return addr.Address.Equals(email, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }
    }
}

