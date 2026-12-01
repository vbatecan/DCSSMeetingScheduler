using MySqlConnector;
using DCSSMeetingScheduler.Shared;
namespace DCSSMeetingScheduler.Forms.Student;
public partial class StudentForm
{
    private string SettingsFile => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DCSSMeetingScheduler", $"student-{loggedUser!.UserId}.json");
    private sealed record Preferences
    {
        public int Tab { get; set; }
        public int Year { get; set; }
        public string Section { get; set; } = "";
        public bool Recent { get; set; } = true;
        public bool Upcoming { get; set; } = true;
        public bool Status { get; set; } = true;
    }
    private Preferences saved = new();
    private void InitializeSettings()
    {
        cmbDefaultTab.Items.Clear();
        cmbDefaultTab.Items.AddRange(new object[] { "Home", "Request a Meeting", "Settings" });
        cmbDefaultTab.DropDownStyle = ComboBoxStyle.DropDownList;
        try
        {
            if (loggedUser != null && File.Exists(SettingsFile))
                saved = System.Text.Json.JsonSerializer.Deserialize<Preferences>(File.ReadAllText(SettingsFile)) ?? new();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            MessageBox.Show("Your saved preferences could not be opened. Default settings will be used for now.", "Student preferences", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        RestoreProfilePreferences();
        RestoreSettings();
        tabStudent.SelectedIndex = cmbDefaultTab.SelectedIndex;
        lblVersion.Text = "Version: " + Application.ProductVersion;
        lblLastLogin.Text = "Last Login: " + DateTime.Now.ToString("g");
        chkEmailNotifications.Enabled = false;
        chkEmailNotifications.Text = "Email notifications (service unavailable)";
        chkConsultationReminders.Enabled = false;
        chkConsultationReminders.Text = "Consultation reminders (service unavailable)";

    }
    private void btnSavePreferences_Click(object? sender, EventArgs e) => SaveSettings();
    private void btnResetPreferences_Click(object? sender, EventArgs e) => RestoreSettings();
    private void RestoreSettings()
    {
        cmbDefaultTab.SelectedIndex = Math.Clamp(saved.Tab, 0, 2);
        chkShowRecentRequests.Checked = saved.Recent;
        chkShowUpcomingMeetings.Checked = saved.Upcoming;
        chkStatusNotifications.Checked = saved.Status;
        pnlRequestsHeader.Visible = saved.Recent;
        tableLayoutPanel1.Visible = saved.Upcoming;
        pnlNotification.Visible = saved.Status && btnMarkAsRead.Enabled;
    }
    private void RestoreProfilePreferences()
    {
        cmbYearLevel.SelectedIndex = Math.Clamp(saved.Year, 0, cmbYearLevel.Items.Count - 1);
        textBox1.Text = saved.Section;
    }

    private bool SaveProfilePreferences(int year, string section)
    {
        if (year == saved.Year && section == saved.Section) return true;
        var next = saved with { Year = year, Section = section };
        return WritePreferences(next, "Your name, ID and program were saved. Your year level and section could not be saved on this device. Check your storage and try Save Changes again.");
    }

    private void SaveSettings()
    {
        if (cmbDefaultTab.SelectedIndex < 0 || cmbDefaultTab.SelectedIndex >= cmbDefaultTab.Items.Count)
        {
            MessageBox.Show("Choose the tab you want to see when you sign in.", "Default tab", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            cmbDefaultTab.Focus();
            return;
        }

        var next = saved with
        {
            Tab = cmbDefaultTab.SelectedIndex,
            Recent = chkShowRecentRequests.Checked,
            Upcoming = chkShowUpcomingMeetings.Checked,
            Status = chkStatusNotifications.Checked
        };
        if (WritePreferences(next, "Your preferences could not be saved on this device. Check your storage and try again."))
        {
            RestoreSettings();
            MessageBox.Show("Preferences saved on this device.", "Student preferences", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private bool WritePreferences(Preferences next, string failureMessage)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsFile)!);
            File.WriteAllText(SettingsFile + ".tmp", System.Text.Json.JsonSerializer.Serialize(next));
            File.Move(SettingsFile + ".tmp", SettingsFile, true);
            saved = next;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(failureMessage, "Student settings", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

    private void ChangePassword(object? sender, EventArgs e)
    {
        if (loggedUser == null) return;
        string current = txtCurrentPassword.Text;
        string password = txtNewPassword.Text;
        string confirm = txtConfirmNewPassword.Text;

        try
        {
            AccountValidation.ValidatePasswordChange(current, password, confirm);
        }
        catch (ValidationException ex)
        {
            MessageBox.Show(ex.Message, "Check your password", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            using var conn = Connection.GetConnection();
            using var cmd = new MySqlCommand("UPDATE users SET user_password = @new, must_change_password = 0 WHERE user_id = @id AND is_active = 1 AND role = 'Student' AND BINARY user_password = BINARY @current", conn);
            cmd.Parameters.AddWithValue("@new", password);
            cmd.Parameters.AddWithValue("@current", current);
            cmd.Parameters.AddWithValue("@id", loggedUser.UserId);
            if (cmd.ExecuteNonQuery() != 1)
            {
                MessageBox.Show("Check your current password and try again. If the problem continues, sign in again.", "Password unchanged", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtCurrentPassword.SelectAll();
                txtCurrentPassword.Focus();
                return;
            }
            loggedUser.UserPassword = password;
            loggedUser.MustChangePassword = false;
            txtCurrentPassword.Clear(); txtNewPassword.Clear(); txtConfirmNewPassword.Clear();
            MessageBox.Show("Password changed successfully.");
        }
        catch (MySqlException)
        {
            MessageBox.Show("We could not confirm the password change. Check your connection and try signing in again.", "Password update", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}

