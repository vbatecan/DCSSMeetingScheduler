using System;
using System.Windows.Forms;
using DCSSMeetingScheduler.Shared;
using MySqlConnector;

namespace DCSSMeetingScheduler.ChangePassword
{
    public partial class ChangePasswordForm : Form
    {
        private readonly int loggedInUserId;
        private readonly string? accountEmail;

        public ChangePasswordForm()
        {
            InitializeComponent();
        }

        public ChangePasswordForm(int userId)
        {
            InitializeComponent();
            loggedInUserId = userId;
        }

        internal ChangePasswordForm(string email) : this()
        {
            accountEmail = email;
        }

        private void chkShowPassword_CheckedChanged(object? sender, EventArgs e)
        {
            if (chkShowPassword.Checked)
            {
                txtCurrentPassword.UseSystemPasswordChar = false;
                txtNewPassword.UseSystemPasswordChar = false;
                txtConfirmPassword.UseSystemPasswordChar = false;
            }
            else
            {
                txtCurrentPassword.UseSystemPasswordChar = true;
                txtNewPassword.UseSystemPasswordChar = true;
                txtConfirmPassword.UseSystemPasswordChar = true;
            }
        }

        private void btnCancel_Click(object? sender, EventArgs e)
        {
            this.Close();
        }

        private void btnChangePassword_Click(object? sender, EventArgs e)
        {
            string currentPassword = txtCurrentPassword.Text;
            string newPassword = txtNewPassword.Text;
            if (loggedInUserId <= 0 && accountEmail == null)
            {
                MessageBox.Show(this, "Return to sign-in and enter your UE email before changing your password.",
                    "Choose an account", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                AccountValidation.ValidatePasswordChange(currentPassword, newPassword, txtConfirmPassword.Text);
                using var conn = Connection.GetConnection();
                string accountCondition = accountEmail == null ? "user_id = @account" : "ue_email = @account";
                using var cmd = new MySqlCommand(
                    $"UPDATE users SET user_password = @new, must_change_password = 0 WHERE {accountCondition} AND is_active = 1 AND BINARY user_password = BINARY @current", conn);
                cmd.Parameters.AddWithValue("@account", accountEmail == null ? (object)loggedInUserId : accountEmail);
                cmd.Parameters.AddWithValue("@current", currentPassword);
                cmd.Parameters.AddWithValue("@new", newPassword);
                if (cmd.ExecuteNonQuery() != 1)
                {
                    lblErrorMessage.Text = "Check your account and current password, then try again.";
                    txtCurrentPassword.Focus();
                    return;
                }

                MessageBox.Show("Password changed successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                txtCurrentPassword.Clear();
                txtNewPassword.Clear();
                txtConfirmPassword.Clear();

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (ValidationException ex)
            {
                MessageBox.Show(this, ex.Message, "Check your password", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (MySqlException)
            {
                MessageBox.Show(this, "We couldn't update your password. Check your connection and try again.",
                    "Password change unavailable", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
