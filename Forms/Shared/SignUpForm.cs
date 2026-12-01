using DCSSMeetingScheduler.Shared;
using MySqlConnector;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace DCSSMeetingScheduler
{
    public partial class SignUpForm : Form
    {
        public string RegisteredEmail { get; private set; } = string.Empty;

        public SignUpForm()
        {
            InitializeComponent();
            cmbRole.SelectedIndex = 0;
            cmbProgramOrDept.SelectedIndex = 0;
        }

        private void chkShowPassword_CheckedChanged(object? sender, EventArgs e)
        {
            if (chkShowPassword.Checked)
            {
                txtPassword.UseSystemPasswordChar = false;
                txtConfirmPassword.UseSystemPasswordChar = false;
            }
            else
            {
                txtPassword.UseSystemPasswordChar = true;
                txtConfirmPassword.UseSystemPasswordChar = true;
            }
        }

        private void btnSignUp_Click(object? sender, EventArgs e)
        {
            lblErrorMessage.Text = "";


            string firstName = txtFirstName.Text.Trim();
            string lastName = txtLastName.Text.Trim();
            string email = txtEmail.Text.Trim();
            string role = cmbRole.SelectedItem != null ? cmbRole.SelectedItem.ToString()! : "";
            string idNumber = txtIdNumber.Text.Trim();
            string programOrDept = cmbProgramOrDept.SelectedItem != null ? cmbProgramOrDept.SelectedItem.ToString()! : "";
            string password = txtPassword.Text;
            string confirmPassword = txtConfirmPassword.Text;

            try
            {
                AccountValidation.ValidateRegistration(firstName, lastName, email, role, idNumber, programOrDept, password, confirmPassword);
            }
            catch (ValidationException ex)
            {
                lblErrorMessage.Text = ex.Message;
                return;
            }

            try
            {
                using (MySqlConnection conn = Connection.GetConnection())
                {
                    EmailVerificationUtil.EnsureSchema(conn);
                    string checkQuery = "SELECT COUNT(*) FROM users WHERE ue_email = @email";
                    using (MySqlCommand checkCmd = new MySqlCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@email", email);
                        long count = Convert.ToInt64(checkCmd.ExecuteScalar());
                        if (count > 0)
                        {
                            lblErrorMessage.Text = "An account with this UE email already exists.";
                            txtEmail.Focus();
                            return;
                        }
                    }

                    bool isFaculty = role.Equals("Faculty", StringComparison.OrdinalIgnoreCase);
                    int isActive = isFaculty ? 0 : 1;

                    string insertQuery = "INSERT INTO users (ue_email, user_password, first_name, last_name, role, id_number, program_or_dept, is_active, must_change_password, email_verified_at) " +
                                         "VALUES (@email, @password, @firstName, @lastName, @role, @idNumber, @programOrDept, @isActive, 0, NULL)";

                    using (MySqlCommand insertCmd = new MySqlCommand(insertQuery, conn))
                    {
                        insertCmd.Parameters.AddWithValue("@email", email);
                        insertCmd.Parameters.AddWithValue("@password", password);
                        insertCmd.Parameters.AddWithValue("@firstName", firstName);
                        insertCmd.Parameters.AddWithValue("@lastName", lastName);
                        insertCmd.Parameters.AddWithValue("@role", role);
                        insertCmd.Parameters.AddWithValue("@idNumber", string.IsNullOrEmpty(idNumber) ? (object)DBNull.Value : idNumber);
                        insertCmd.Parameters.AddWithValue("@programOrDept", string.IsNullOrEmpty(programOrDept) ? (object)DBNull.Value : programOrDept);
                        insertCmd.Parameters.AddWithValue("@isActive", isActive);

                        int rowsAffected = insertCmd.ExecuteNonQuery();
                        if (rowsAffected != 1)
                        {
                            lblErrorMessage.Text = "Failed to create account. Please try again.";
                            return;
                        }
                    }
                }
                RegisteredEmail = email;
                if (role == "Faculty")
                {
                    MessageBox.Show(this, "Your registration has been submitted. You can sign in once an administrator approves your faculty account.",
                        "Faculty approval pending", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    DialogResult = DialogResult.OK;
                    Close();
                    return;
                }
                string notice = "We sent a six-digit code to your UE email. Check your inbox or spam folder.";
                bool deliveryFailed = false;
                try
                {
                    EmailVerificationUtil.Send(email);
                }
                catch (Exception ex) when (ex is ValidationException or MailDeliveryException or MySqlException)
                {
                    notice = "Your account was created. If no email arrives, wait one minute and select Resend Code.";
                    deliveryFailed = true;
                }

                using var verification = new VerifyEmailForm(email, notice, deliveryFailed);
                verification.ShowDialog(this);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (MySqlException ex) when (ex.Number == 1062)
            {
                lblErrorMessage.Text = "This UE email already has an account. Sign in with it or enter another email.";
                txtEmail.Focus();
            }
            catch (MySqlException)
            {
                lblErrorMessage.Text = "We couldn't create your account. Check your connection and try again.";
            }
        }

        private void btnCancel_Click(object? sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
