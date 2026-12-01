using System;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace DCSSMeetingScheduler.Shared
{
    public class ValidationException : Exception
    {
        public ValidationException(string message) : base(message) { }
    }

    public static partial class ValidationUtil
    {
        [GeneratedRegex(@"[\x00-\x08\x0B\x0C\x0E-\x1F\x7F]")]
        private static partial Regex ControlCharRegex();

        [GeneratedRegex(@"@ue\.edu\.ph$", RegexOptions.IgnoreCase)]
        private static partial Regex UeDomainRegex();

        [GeneratedRegex(@"^\d{6}$")]
        private static partial Regex SixDigitRegex();

        public static string ValidateText(string? raw, string label, int maxLength, bool required = true)
        {
            string value = raw ?? string.Empty;
            if (ControlCharRegex().IsMatch(value))
            {
                throw new ValidationException($"{label} contains invalid characters.");
            }

            value = value.Trim();
            if (required && value.Length == 0)
            {
                throw new ValidationException($"{label} is required.");
            }

            if (value.Length > maxLength)
            {
                throw new ValidationException($"{label} must be {maxLength} characters or fewer.");
            }

            return value;
        }

        public static string ValidateEmail(string? raw)
        {
            string email = ValidateText(raw, "UE email address", 100, required: true);
            bool validFormat;
            try
            {
                var addr = new MailAddress(email);
                validFormat = addr.Address.Equals(email, StringComparison.OrdinalIgnoreCase);
            }
            catch (FormatException)
            {
                validFormat = false;
            }

            if (!validFormat || !UeDomainRegex().IsMatch(email))
            {
                throw new ValidationException("Enter a valid UE email address ending in @ue.edu.ph.");
            }

            return email.ToLowerInvariant();
        }

        public static string ValidatePassword(string? raw, string label, bool isNew = false)
        {
            string value = raw ?? string.Empty;
            if (value.IndexOf('\0') >= 0)
            {
                throw new ValidationException($"{label} is invalid.");
            }

            if (value.Length == 0 || (isNew && (value.Length < 6 || string.IsNullOrWhiteSpace(value))))
            {
                throw new ValidationException(isNew
                    ? $"{label} must contain at least 6 characters and cannot be blank."
                    : $"{label} is required.");
            }

            if (value.Length > 64)
            {
                throw new ValidationException($"{label} must be 64 characters or fewer.");
            }

            return value;
        }

        public static string ValidateChoice(string? raw, string label, string[] allowed, string? defaultValue = null)
        {
            string value = ValidateText(raw, label, 100, required: false);
            if (value.Length == 0 && defaultValue != null)
            {
                value = defaultValue;
            }

            foreach (string option in allowed)
            {
                if (string.Equals(value, option, StringComparison.Ordinal))
                {
                    return option;
                }
            }

            throw new ValidationException($"Please select a valid {label.ToLowerInvariant()}.");
        }

        public static (string FirstName, string LastName) SplitFullName(string? raw)
        {
            string fullName = ValidateText(raw, "Full name", 101, required: true);
            string[] parts = Regex.Split(fullName, @"\s+");
            if (parts.Length < 2 || string.IsNullOrWhiteSpace(parts[1]))
            {
                throw new ValidationException("Please enter both your first and last name.");
            }

            string first = ValidateText(parts[0], "First name", 50, required: true);
            string last = ValidateText(string.Join(" ", parts, 1, parts.Length - 1), "Last name", 50, required: true);
            return (first, last);
        }

        public static string ValidateVerificationCode(string? raw)
        {
            string code = (raw ?? string.Empty).Trim();
            if (!SixDigitRegex().IsMatch(code))
            {
                throw new ValidationException("Enter the six-digit code from your verification email.");
            }

            return code;
        }

        public static bool VerifyPassword(string password, string stored)
        {
            byte[] left = Encoding.UTF8.GetBytes(password);
            byte[] right = Encoding.UTF8.GetBytes(stored);
            return CryptographicOperations.FixedTimeEquals(left, right);
        }
    }
}

