using System.Data;
using DCSSMeetingScheduler.Admin;
using DCSSMeetingScheduler.Faculty;
using DCSSMeetingScheduler.Forms.Student;
using DCSSMeetingScheduler.Shared;
using MySqlConnector;

namespace DCSSMeetingScheduler
{
    public partial class LoginForm : Form
    {
        public LoginForm()
        {
            InitializeComponent();
        }

        private void btnLogin_Click(object? sender, EventArgs e)
        {
            loginErrorProvider.Clear();
            lblErrorMessage.Text = "";
            string email = txtEmail.Text.Trim();
            bool valid = true;
            try
            {
                email = ValidationUtil.ValidateEmail(email);
            }
            catch (ValidationException ex)
            {
                loginErrorProvider.SetError(txtEmail, ex.Message);
                valid = false;
            }
            try
            {
                ValidationUtil.ValidatePassword(txtPassword.Text, "Password");
            }
            catch (ValidationException ex)
            {
                loginErrorProvider.SetError(txtPassword, ex.Message);
                valid = false;
            }
            if (!valid)
            {
                Control firstInvalid = loginErrorProvider.GetError(txtEmail).Length > 0 ? txtEmail : txtPassword;
                lblErrorMessage.Text = loginErrorProvider.GetError(firstInvalid);
                firstInvalid.Focus();
                return;
            }

            User? user;
            bool needsVerification;
            try
            {
                using var conn = Connection.GetConnection();
                EmailVerificationUtil.EnsureSchema(conn);
                using var cmd = new MySqlCommand("SELECT * FROM users WHERE ue_email = @email AND user_password = @password", conn);
                cmd.Parameters.AddWithValue("@email", email);
                cmd.Parameters.AddWithValue("@password", txtPassword.Text);
                using var reader = cmd.ExecuteReader(CommandBehavior.SingleRow);
                user = reader.Read() ? User.FromReader(reader) : null;
                needsVerification = user?.Role == UserRole.Student && reader.IsDBNull(reader.GetOrdinal("email_verified_at"));
            }
            catch (MySqlException)
            {
                MessageBox.Show(this, "Unable to connect to the database. Please try again.", "Login Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (user == null || !user.UeEmail.Equals(email, StringComparison.OrdinalIgnoreCase) || user.UserPassword != txtPassword.Text)
            {
                loginErrorProvider.SetError(txtPassword, "Invalid email or password.");
                MessageBox.Show(this, "Invalid email or password. Please try again.", "Login Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                txtPassword.SelectAll();
                txtPassword.Focus();
                return;
            }

            if (needsVerification && user.IsActive)
            {
                using var verification = new VerifyEmailForm(email, "Enter the code from your UE email, or select Resend Code to get a new one.");
                if (verification.ShowDialog(this) == DialogResult.OK)
                    lblErrorMessage.Text = "Email verified. Select Login to continue.";
                return;
            }

            if (!user.IsActive)
            {
                if (user.Role == UserRole.Faculty)
                {
                    loginErrorProvider.SetError(txtEmail, "Faculty account pending administrator approval.");
                    MessageBox.Show(this, "Your faculty account is pending administrator approval. Please wait for an administrator to verify and activate your account.", "Pending Approval", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    loginErrorProvider.SetError(txtEmail, "Account disabled.");
                    MessageBox.Show(this, "Your account is currently disabled. Please contact the administrator.", "Account Disabled", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                return;
            }

            Form? dashboard = user.Role switch
            {
                UserRole.Admin => new AdminForm(user),
                UserRole.Faculty => new FacultyForm(user),
                UserRole.Student => new StudentForm(user),
                _ => null
            };
            if (dashboard == null)
            {
                MessageBox.Show(this, "This account has an unsupported role.", "Login Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            dashboard.Owner = this;
            Hide();
            dashboard.Show();
        }

        private void LoginInput_TextChanged(object? sender, EventArgs e)
        {
            if (sender is Control input)
            {
                loginErrorProvider.SetError(input, "");
                lblErrorMessage.Text = "";
            }
        }

        internal void DashboardClosed(Form dashboard)
        {
            dashboard.Owner = null;
            if (IsDisposed || Disposing)
                return;

            if (dashboard.DialogResult == DialogResult.Retry)
            {
                loginErrorProvider.Clear();
                txtPassword.Clear();
                chkShowPassword.Checked = false;
                lblErrorMessage.Text = "";
                Show();
                Activate();
                txtPassword.Focus();
            }
            else
            {
                Close();
            }
        }

        private void btnCancel_Click(object? sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void chkShowPassword_CheckedChanged(object? sender, EventArgs e)
        {
            if (chkShowPassword.Checked)
            {
                txtPassword.UseSystemPasswordChar = false;
            }
            else
            {
                txtPassword.UseSystemPasswordChar = true;
            }
        }

        private void btnChangePassword_Click(object? sender, EventArgs e)
        {
            try
            {
                string email = ValidationUtil.ValidateEmail(txtEmail.Text);
                using var form = new ChangePassword.ChangePasswordForm(email);
                form.ShowDialog(this);
            }
            catch (ValidationException ex)
            {
                lblErrorMessage.Text = ex.Message;
                txtEmail.Focus();
            }
        }

        private void lnkForgotPassword_LinkClicked(object? sender, LinkLabelLinkClickedEventArgs e)
        {
            MessageBox.Show(this, "Contact your scheduler administrator for help resetting your password.",
                "Password reset", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void lnkSignUp_LinkClicked(object? sender, LinkLabelLinkClickedEventArgs e)
        {
            SignUpForm signUpForm = new SignUpForm();
            Hide();
            DialogResult result = signUpForm.ShowDialog();
            if (result == DialogResult.OK && !string.IsNullOrEmpty(signUpForm.RegisteredEmail))
            {
                txtEmail.Text = signUpForm.RegisteredEmail;
                txtPassword.Clear();
                txtPassword.Focus();
            }
            Show();
        }
    }
}
