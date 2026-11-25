using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using MySqlConnector;

namespace DCSSMeetingScheduler.Shared
{
    public static class EmailVerificationUtil
    {
        private static DateTime _nextSendAllowedUtc = DateTime.MinValue;
        private static readonly object _cooldownLock = new();

        public static void EnsureSchema(MySqlConnection conn)
        {
            var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var cmd = new MySqlCommand("SHOW COLUMNS FROM users", conn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    existing.Add(reader.GetString(0));
                }
            }

            var columns = new Dictionary<string, string>
            {
                ["email_verified_at"] = "DATETIME NULL DEFAULT CURRENT_TIMESTAMP",
                ["verification_code_hash"] = "CHAR(64) NULL DEFAULT NULL",
                ["verification_expires_at"] = "DATETIME NULL DEFAULT NULL",
                ["verification_attempts"] = "TINYINT UNSIGNED NOT NULL DEFAULT 0",
                ["verification_sent_at"] = "DATETIME NULL DEFAULT NULL",
            };

            var alters = new List<string>();
            foreach (var (name, def) in columns)
            {
                if (!existing.Contains(name))
                {
                    alters.Add($"ADD COLUMN `{name}` {def}");
                }
            }

            if (alters.Count > 0)
            {
                using var alterCmd = new MySqlCommand("ALTER TABLE users " + string.Join(", ", alters), conn);
                alterCmd.ExecuteNonQuery();
            }
        }

        public static void Send(string rawEmail)
        {
            string email = ValidationUtil.ValidateEmail(rawEmail);

            lock (_cooldownLock)
            {
                if (_nextSendAllowedUtc > DateTime.UtcNow)
                {
                    throw new ValidationException("Please wait one minute before requesting another code.");
                }
                _nextSendAllowedUtc = DateTime.UtcNow.AddSeconds(60);
            }

            string code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString("D6");
            string codeHash = HashCode(code);

            using (var conn = Connection.GetConnection())
            {
                EnsureSchema(conn);
                using var tx = conn.BeginTransaction();
                try
                {
                    int userId;
                    bool isActive;
                    bool alreadyVerified;
                    DateTime? sentAt = null;

                    using (var cmd = new MySqlCommand(
                        "SELECT user_id, is_active, email_verified_at, verification_sent_at, NOW() AS db_now FROM users WHERE ue_email = @email FOR UPDATE",
                        conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@email", email);
                        using var reader = cmd.ExecuteReader();
                        if (!reader.Read())
                        {
                            throw new ValidationException("Unable to send a code for this account. Check the email address or contact the administrator.");
                        }

                        userId = reader.GetInt32("user_id");
                        isActive = reader.GetBoolean("is_active");
                        alreadyVerified = !reader.IsDBNull(reader.GetOrdinal("email_verified_at"));
                        int sentOrdinal = reader.GetOrdinal("verification_sent_at");
                        if (!reader.IsDBNull(sentOrdinal))
                        {
                            sentAt = reader.GetDateTime(sentOrdinal);
                        }
                        DateTime dbNow = reader.GetDateTime("db_now");

                        if (!isActive)
                        {
                            throw new ValidationException("Unable to send a code for this account. Check the email address or contact the administrator.");
                        }
                        if (alreadyVerified)
                        {
                            throw new ValidationException("This email address is already verified. You can log in.");
                        }
                        if (sentAt.HasValue && sentAt.Value > dbNow.AddSeconds(-60))
                        {
                            throw new ValidationException("Please wait one minute before requesting another code.");
                        }
                    }

                    using (var updateCmd = new MySqlCommand(
                        "UPDATE users SET verification_code_hash = @hash, verification_expires_at = DATE_ADD(NOW(), INTERVAL 10 MINUTE), verification_attempts = 0, verification_sent_at = NOW() WHERE user_id = @id",
                        conn, tx))
                    {
                        updateCmd.Parameters.AddWithValue("@hash", codeHash);
                        updateCmd.Parameters.AddWithValue("@id", userId);
                        updateCmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }

            Mailer.SendVerification(email, code);
        }

        public static void Verify(string rawEmail, string rawCode)
        {
            string email = ValidationUtil.ValidateEmail(rawEmail);
            string code = ValidationUtil.ValidateVerificationCode(rawCode);

            using var conn = Connection.GetConnection();
            EnsureSchema(conn);
            using var tx = conn.BeginTransaction();
            try
            {
                int userId;
                bool isActive;
                bool alreadyVerified;
                string? storedHash = null;
                DateTime? expiresAt = null;
                int attempts;
                DateTime dbNow;

                using (var cmd = new MySqlCommand(
                    "SELECT user_id, is_active, email_verified_at, verification_code_hash, verification_expires_at, verification_attempts, NOW() AS db_now FROM users WHERE ue_email = @email FOR UPDATE",
                    conn, tx))
                {
                    cmd.Parameters.AddWithValue("@email", email);
                    using var reader = cmd.ExecuteReader();
                    if (!reader.Read())
                    {
                        throw new ValidationException("This verification request is unavailable. Check the email address or contact the administrator.");
                    }

                    userId = reader.GetInt32("user_id");
                    isActive = reader.GetBoolean("is_active");
                    alreadyVerified = !reader.IsDBNull(reader.GetOrdinal("email_verified_at"));
                    int hashOrdinal = reader.GetOrdinal("verification_code_hash");
                    if (!reader.IsDBNull(hashOrdinal))
                    {
                        storedHash = reader.GetString(hashOrdinal);
                    }
                    int expOrdinal = reader.GetOrdinal("verification_expires_at");
                    if (!reader.IsDBNull(expOrdinal))
                    {
                        expiresAt = reader.GetDateTime(expOrdinal);
                    }
                    attempts = reader.GetInt32("verification_attempts");
                    dbNow = reader.GetDateTime("db_now");
                }

                if (!isActive)
                {
                    throw new ValidationException("This verification request is unavailable. Check the email address or contact the administrator.");
                }
                if (alreadyVerified)
                {
                    throw new ValidationException("This email address is already verified. You can log in.");
                }
                if (string.IsNullOrEmpty(storedHash) || !expiresAt.HasValue || expiresAt.Value <= dbNow)
                {
                    throw new ValidationException("Your code has expired or has not been sent. Please request a new code.");
                }
                if (attempts >= 5)
                {
                    throw new ValidationException("Too many incorrect codes. Request a new code before trying again.");
                }

                byte[] expectedBytes = Encoding.UTF8.GetBytes(storedHash);
                byte[] actualBytes = Encoding.UTF8.GetBytes(HashCode(code));
                if (!CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes))
                {
                    using (var incCmd = new MySqlCommand("UPDATE users SET verification_attempts = verification_attempts + 1 WHERE user_id = @id", conn, tx))
                    {
                        incCmd.Parameters.AddWithValue("@id", userId);
                        incCmd.ExecuteNonQuery();
                    }
                    tx.Commit();

                    int remaining = 4 - attempts;
                    string attemptsLabel = remaining == 1 ? "attempt" : "attempts";
                    throw new ValidationException(remaining > 0
                        ? $"Incorrect verification code. You have {remaining} {attemptsLabel} remaining."
                        : "Too many incorrect codes. Please request a new code.");
                }

                using (var verifyCmd = new MySqlCommand(
                    "UPDATE users SET email_verified_at = NOW(), verification_code_hash = NULL, verification_expires_at = NULL, verification_attempts = 0 WHERE user_id = @id",
                    conn, tx))
                {
                    verifyCmd.Parameters.AddWithValue("@id", userId);
                    verifyCmd.ExecuteNonQuery();
                }

                tx.Commit();
            }
            catch
            {
                if (tx.Connection != null)
                {
                    tx.Rollback();
                }
                throw;
            }
        }

        private static string HashCode(string code)
        {
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(code));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }
    }
}

