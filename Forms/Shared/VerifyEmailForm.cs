using System;
using System.Drawing;
using System.Windows.Forms;
using DCSSMeetingScheduler.Shared;
using MySqlConnector;

namespace DCSSMeetingScheduler
{
    public partial class VerifyEmailForm : Form
    {
        public string VerifiedEmail { get; private set; } = string.Empty;

        public VerifyEmailForm(string? email = null, string? initialNotice = null, bool isWarning = false)
        {
            InitializeComponent();
            if (!string.IsNullOrWhiteSpace(email))
            {
                txtEmail.Text = email.Trim().ToLowerInvariant();
                txtEmail.ReadOnly = true;
            }

            if (!string.IsNullOrWhiteSpace(initialNotice))
            {
                ShowStatus(initialNotice, isError: isWarning);
            }
        }

        private void ShowStatus(string message, bool isError)
        {
            lblStatusMessage.ForeColor = isError
                ? Color.FromArgb(220, 38, 38)
                : Color.FromArgb(6, 95, 70);
            lblStatusMessage.Text = message;
        }

        private bool TryReadEmail(out string email)
        {
            try
            {
                email = ValidationUtil.ValidateEmail(txtEmail.Text);
                return true;
            }
            catch (ValidationException ex)
            {
                email = string.Empty;
                ShowStatus(ex.Message, isError: true);
                txtEmail.Focus();
                return false;
            }
        }

        private void btnVerify_Click(object? sender, EventArgs e)
        {
            if (!TryReadEmail(out string email))
                return;
            lblStatusMessage.Text = string.Empty;
            btnVerify.Enabled = false;
            btnResend.Enabled = false;
            try
            {
                EmailVerificationUtil.Verify(email, txtCode.Text);
                VerifiedEmail = email;
                MessageBox.Show(this, "Your UE email address is verified.", "Email verified", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (ValidationException ex)
            {
                ShowStatus(ex.Message, isError: true);
                txtCode.Focus();
            }
            catch (MySqlException)
            {
                ShowStatus("We could not complete your request. Please try again shortly.", isError: true);
            }
            finally
            {
                if (!IsDisposed)
                {
                    btnVerify.Enabled = true;
                    btnResend.Enabled = true;
                }
            }
        }

        private void btnResend_Click(object? sender, EventArgs e)
        {
            if (!TryReadEmail(out string email))
                return;
            lblStatusMessage.Text = string.Empty;
            btnVerify.Enabled = false;
            btnResend.Enabled = false;
            try
            {
                EmailVerificationUtil.Send(email);
                ShowStatus("A new verification code has been sent. Check your inbox and spam folder. Only the latest code will work.", isError: false);
                txtCode.Clear();
                txtCode.Focus();
            }
            catch (Exception ex) when (ex is ValidationException or MailDeliveryException)
            {
                ShowStatus(ex.Message, isError: true);
            }
            catch (MySqlException)
            {
                ShowStatus("We could not complete your request. Please try again shortly.", isError: true);
            }
            finally
            {
                if (!IsDisposed)
                {
                    btnVerify.Enabled = true;
                    btnResend.Enabled = true;
                }
            }
        }

        private void btnBack_Click(object? sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
