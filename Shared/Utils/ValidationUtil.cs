using System;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;

namespace DCSSMeetingScheduler.Shared
{
    public class ValidationException : Exception
    {
        public ValidationException(string message) : base(message) { }
    }

    public static class ValidationUtil
    {
        public static bool IsVerificationCode(string code)
        {
            return code.Length == 6 && code.All(char.IsAsciiDigit);
        }

        private static bool IsHiddenCharacter(char character)
        {
            return char.IsControl(character) && character != '\t' && character != '\n' && character != '\r';
        }

        public static string ValidateText(string? raw, string label, int maxLength, bool required = true)
        {
            string value = raw ?? string.Empty;
            if (value.Any(IsHiddenCharacter))
            {
                throw new ValidationException($"Remove hidden characters from the {label.ToLowerInvariant()} field and try again.");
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
            if (email.Any(char.IsWhiteSpace) || !MailAddress.TryCreate(email, out var address)
                || address.Address != email || !address.Host.Equals("ue.edu.ph", StringComparison.OrdinalIgnoreCase))
            {
                throw new ValidationException("Enter a valid UE email address ending in @ue.edu.ph.");
            }

            string username = address.User;
            if (username.StartsWith('.') || username.EndsWith('.') || username.Contains(".."))
            {
                throw new ValidationException("Check the dots in your UE email address. Use a single dot between parts of your name.");
            }

            return email.ToLowerInvariant();
        }

        public static string ValidatePassword(string? raw, string label, bool isNew = false)
        {
            string value = raw ?? string.Empty;
            if (value.IndexOf('\0') >= 0)
            {
                throw new ValidationException($"Retype the {label.ToLowerInvariant()} field to remove hidden characters.");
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
            string[] parts = fullName.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2)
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
            if (!IsVerificationCode(code))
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

