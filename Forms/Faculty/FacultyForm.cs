using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using DCSSMeetingScheduler;
using DCSSMeetingScheduler.Shared;
using MySqlConnector;

namespace DCSSMeetingScheduler.Faculty
{
    public partial class FacultyForm : Form
    {
        private User? loggedInUser = null;
        private int selectedAvailabilityId = -1;
        private static int defaultTabIndex = 0;

        public FacultyForm()
        {
            InitializeComponent();
        }

        public FacultyForm(User user)
        {
            InitializeComponent();
            loggedInUser = user;
        }

        private void Faculty_Load(object sender, EventArgs e)
        {
            if (loggedInUser is not { UserId: > 0, IsActive: true, Role: UserRole.Faculty })
            {
                MessageBox.Show("Sign in with an active faculty account to open this dashboard.", "Faculty sign-in required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                DialogResult = DialogResult.Retry;
                Close();
                return;
            }

            LoadFacultyProfile();
            LoadApplicationInfo();
            InitializePreferences();
            InitializeRequestFilters();
            comboBox1.Items.AddRange(FacultyValidation.Days);
            InitializeRecentRequestsGrid();
            LoadAvailability();
            LoadRequests();
            LoadHomePage();

            tabFaculty.SelectedIndexChanged += tabFaculty_SelectedIndexChanged;

            if (defaultTabIndex >= 0 && defaultTabIndex < tabFaculty.TabCount)
            {
                tabFaculty.SelectedIndex = defaultTabIndex;
            }
        }

        private void tabFaculty_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (tabFaculty.SelectedIndex == 0)
            {
                LoadHomePage();
            }
            else if (tabFaculty.SelectedIndex == 1)
            {
                LoadRequests();
            }
            else if (tabFaculty.SelectedIndex == 2)
            {
                LoadAvailability();
            }
        }

        private void LoadHomePage()
        {
            UpdateDashboardCounts();
            LoadRecentMeetings();
            UpdateHomeNotifications();
        }

        private void InitializeRecentRequestsGrid()
        {
            dataGridView2.AutoGenerateColumns = false;
            dataGridView2.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView2.MultiSelect = false;
            dataGridView2.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            dataGridView2.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            request_id.DataPropertyName = "appointment_id";
            Stud_Name.DataPropertyName = "student_name";
            Date.DataPropertyName = "meeting_datetime";
            Date.DefaultCellStyle.Format = "MMM dd, yyyy";
            Start.DataPropertyName = "meeting_datetime";
            Start.DefaultCellStyle.Format = "hh:mm tt";
            End.DataPropertyName = "meeting_end_datetime";
            End.DefaultCellStyle.Format = "hh:mm tt";
            End.DefaultCellStyle.NullValue = "N/A";
            MStatus.DataPropertyName = "status";
            FRemarks.DataPropertyName = "faculty_remarks";
            FRemarks.DefaultCellStyle.NullValue = "";
            dataGridView2.CellDoubleClick += RecentRequest_CellDoubleClick;
            dataGridView2.Paint += (_, e) =>
            {
                if (dataGridView2.Rows.Count == 0)
                {
                    Rectangle area = dataGridView2.ClientRectangle;
                    area.Y += dataGridView2.ColumnHeadersHeight;
                    area.Height -= dataGridView2.ColumnHeadersHeight;
                    TextRenderer.DrawText(e.Graphics, recentRequestsMessage, dataGridView2.Font,
                        area, Color.DimGray, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            };
        }

        private string recentRequestsMessage = "No meeting requests yet.";

        private void RecentRequest_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return;

            int id = Convert.ToInt32(dataGridView2.Rows[e.RowIndex].Cells["request_id"].Value);
            textBox3.Clear();
            comboBox2.SelectedItem = "All";
            tabFaculty.SelectedTab = tabRequest;
            Requests.ClearSelection();
            Requests.CurrentCell = null;
            foreach (DataGridViewRow row in Requests.Rows)
            {
                if (Convert.ToInt32(row.Cells["Req_ID"].Value) == id)
                {
                    Requests.CurrentCell = row.Cells["Sname"];
                    row.Selected = true;
                    Requests.FirstDisplayedScrollingRowIndex = row.Index;
                    break;
                }
            }
        }

        private void LoadRecentMeetings()
        {
            if (loggedInUser == null)
            {
                return;
            }

            try
            {
                using (MySqlConnection conn = Connection.GetConnection())
                {
                    string query = """
                        SELECT appointments.appointment_id,
                               CONCAT(users.first_name, ' ', users.last_name) AS student_name,
                               appointments.meeting_datetime,
                               appointments.meeting_end_datetime,
                               appointments.status,
                               appointments.faculty_remarks
                        FROM appointments
                        JOIN users ON appointments.student_id = users.user_id
                        WHERE appointments.faculty_id = @facultyId
                        ORDER BY appointments.created_at DESC, appointments.appointment_id DESC
                        """;

                    using (MySqlCommand cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@facultyId", loggedInUser.UserId);

                        using (MySqlDataAdapter da = new MySqlDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();
                            da.Fill(dt);

                            recentRequestsMessage = "No meeting requests yet.";
                            dataGridView2.DataSource = dt;
                            dataGridView2.ClearSelection();
                            dataGridView2.CurrentCell = null;
                            dataGridView2.Invalidate();
                        }
                    }
                }
            }
            catch (Exception)
            {
                recentRequestsMessage = "Unable to load meeting requests. Click Refresh to try again.";
                dataGridView2.DataSource = null;
                dataGridView2.Invalidate();
                MessageBox.Show("Your recent meetings could not be loaded. Check your connection and click Refresh.", "Faculty dashboard", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void UpdateHomeNotifications()
        {
            if (loggedInUser == null)
            {
                return;
            }

            try
            {
                using (MySqlConnection conn = Connection.GetConnection())
                {
                    string query = "SELECT COUNT(*) FROM appointments WHERE faculty_id = @facultyId AND status = 'Pending'";
                    using (MySqlCommand cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@facultyId", loggedInUser.UserId);
                        int pendingCount = Convert.ToInt32(cmd.ExecuteScalar());

                        if (pendingCount > 0)
                        {
                            lblNotifs.Text = "You have " + pendingCount + " pending meeting request(s) awaiting your review.";
                        }
                        else
                        {
                            lblNotifs.Text = "You have no pending meeting requests.";
                        }
                    }
                }
            }
            catch (Exception)
            {
                MessageBox.Show("Your pending request count could not be loaded. Check your connection and click Refresh.", "Faculty dashboard", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void LoadFacultyProfile()
        {
            if (loggedInUser != null)
            {
                txtFacultyName.Text = loggedInUser.FirstName + " " + loggedInUser.LastName;
                txtFacultyEmail.Text = loggedInUser.UeEmail;
                txtDepartment.Text = loggedInUser.ProgramOrDept;
                txtPosition.Text = loggedInUser.Role.ToString();
            }
        }

        private void btnEditProfile_Click(object sender, EventArgs e)
        {
            if (btnEditProfile.Text == "Edit Profile")
            {
                txtFacultyName.ReadOnly = false;
                txtDepartment.ReadOnly = false;
                txtFacultyName.Focus();

                btnEditProfile.Text = "Save Profile";
                btnEditProfile.BackColor = Color.ForestGreen;
            }
            else if (btnEditProfile.Text == "Save Profile")
            {
                if (loggedInUser == null) return;

                try
                {
                    var (firstName, lastName) = ValidationUtil.SplitFullName(txtFacultyName.Text);
                    string department = ValidationUtil.ValidateText(txtDepartment.Text, "Department", 50);
                    using var conn = Connection.GetConnection();
                    using var cmd = new MySqlCommand("UPDATE users SET first_name = @firstName, last_name = @lastName, program_or_dept = @department WHERE user_id = @userId AND is_active = 1", conn);
                    cmd.Parameters.AddWithValue("@firstName", firstName);
                    cmd.Parameters.AddWithValue("@lastName", lastName);
                    cmd.Parameters.AddWithValue("@department", department);
                    cmd.Parameters.AddWithValue("@userId", loggedInUser.UserId);
                    if (cmd.ExecuteNonQuery() != 1)
                    {
                        MessageBox.Show("Your account is no longer available. Sign in again before editing your profile.", "Profile unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    loggedInUser.FirstName = firstName;
                    loggedInUser.LastName = lastName;
                    loggedInUser.ProgramOrDept = department;
                    LoadFacultyProfile();
                    txtFacultyName.ReadOnly = true;
                    txtDepartment.ReadOnly = true;

                    btnEditProfile.Text = "Edit Profile";
                    btnEditProfile.BackColor = Color.SeaGreen;

                    MessageBox.Show("Profile updated successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (ValidationException ex)
                {
                    MessageBox.Show(ex.Message, "Check your entry", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                catch (Exception)
                {
                    MessageBox.Show("Your profile could not be saved. Check your connection and try saving again.", "Faculty dashboard", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void btnChangePassword_Click(object sender, EventArgs e)
        {
            if (loggedInUser == null) return;

            try
            {
                string currentPassword = txtCurrentPassword.Text;
                string newPassword = txtNewPassword.Text;
                AccountValidation.ValidatePasswordChange(currentPassword, newPassword, txtConfirmPassword.Text);

                using var conn = Connection.GetConnection();
                using var cmd = new MySqlCommand("UPDATE users SET user_password = @password, must_change_password = 0 WHERE user_id = @userId AND is_active = 1 AND BINARY user_password = BINARY @current", conn);
                cmd.Parameters.AddWithValue("@password", newPassword);
                cmd.Parameters.AddWithValue("@current", currentPassword);
                cmd.Parameters.AddWithValue("@userId", loggedInUser.UserId);
                if (cmd.ExecuteNonQuery() != 1)
                {
                    MessageBox.Show("Check your current password and try again. If your account has changed, sign in again.", "Password unchanged", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtCurrentPassword.Focus();
                    return;
                }

                loggedInUser.UserPassword = newPassword;
                loggedInUser.MustChangePassword = false;
                MessageBox.Show("Password changed successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                txtCurrentPassword.Clear();
                txtNewPassword.Clear();
                txtConfirmPassword.Clear();
            }
            catch (ValidationException ex)
            {
                MessageBox.Show(ex.Message, "Check your entry", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception)
            {
                MessageBox.Show("Your password change could not be confirmed. Check your connection before trying again.", "Faculty dashboard", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void LoadApplicationInfo()
        {
            lblVersionValue.Text = "1.0.0";
            lblDatabaseValue.Text = "Connected (dcss_db)";
            lblLastLoginValue.Text = DateTime.Now.ToString("MMM dd, yyyy hh:mm tt");
        }

        private void InitializePreferences()
        {
            cmbDefaultTab.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbDefaultTab.Items.Clear();
            cmbDefaultTab.Items.Add("Home");
            cmbDefaultTab.Items.Add("Request");
            cmbDefaultTab.Items.Add("Availability");
            cmbDefaultTab.Items.Add("Setting");

            if (defaultTabIndex >= 0 && defaultTabIndex < cmbDefaultTab.Items.Count)
            {
                cmbDefaultTab.SelectedIndex = defaultTabIndex;
            }
            else
            {
                cmbDefaultTab.SelectedIndex = 0;
            }

            chkEmailNotif.Checked = true;
            chkDesktopNotif.Checked = true;
            chkConsultationReminder.Checked = true;

            chkShowRequestDashboard.Checked = true;
            chkShowRecentRequestDashboard.Checked = true;
        }

        private void btnSavePreferences_Click(object sender, EventArgs e)
        {
            if (cmbDefaultTab.SelectedIndex < 0 || cmbDefaultTab.SelectedIndex >= tabFaculty.TabCount)
            {
                MessageBox.Show("Choose the tab you want to see when you open the faculty dashboard.", "Choose a default tab", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbDefaultTab.Focus();
                return;
            }
            defaultTabIndex = cmbDefaultTab.SelectedIndex;
            tabFaculty.SelectedIndex = defaultTabIndex;

            grpRecentMeet.Visible = chkShowRecentRequestDashboard.Checked;
            dataGridView2.Visible = chkShowRecentRequestDashboard.Checked;
            grpOverview.Visible = chkShowRequestDashboard.Checked;

            MessageBox.Show("Preferences saved successfully!", "Preferences", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void btnRefreshPreferences_Click(object sender, EventArgs e)
        {
            defaultTabIndex = 0;
            cmbDefaultTab.SelectedIndex = 0;
            tabFaculty.SelectedIndex = 0;

            chkEmailNotif.Checked = true;
            chkDesktopNotif.Checked = true;
            chkConsultationReminder.Checked = true;

            chkShowRequestDashboard.Checked = true;
            chkShowRecentRequestDashboard.Checked = true;

            grpRecentMeet.Visible = true;
            dataGridView2.Visible = true;
            grpOverview.Visible = true;

            MessageBox.Show("Preferences reset to default values.", "Preferences", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void cmbDefaultTab_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (cmbDefaultTab.SelectedIndex >= 0)
            {
                defaultTabIndex = cmbDefaultTab.SelectedIndex;
            }
        }

        private void InitializeRequestFilters()
        {
            comboBox2.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBox2.Items.Clear();
            comboBox2.Items.AddRange(FacultyValidation.StatusFilters);
            comboBox2.SelectedIndex = 0;

            button3.Click += button3_Click;
            button4.Click += button4_Click;
            btnRefresh.Click += btnRefresh_Click;
            textBox3.TextChanged += textBox3_TextChanged;
            comboBox2.SelectedIndexChanged += comboBox2_SelectedIndexChanged;
        }

        private void LoadRequests()
        {
            if (loggedInUser == null)
            {
                return;
            }

            try
            {
                string search = ValidationUtil.ValidateText(textBox3.Text, "Request search", textBox3.MaxLength, required: false);
                string statusFilter = ValidationUtil.ValidateChoice(comboBox2.SelectedItem as string, "request status", FacultyValidation.StatusFilters);
                using (MySqlConnection conn = Connection.GetConnection())
                {
                    string query = "SELECT a.appointment_id, " +
                                   "CONCAT(u.first_name, ' ', u.last_name) AS student_name, " +
                                   "IFNULL(u.program_or_dept, 'N/A') AS program_or_dept, " +
                                   "a.purpose, " +
                                   "DATE_FORMAT(a.meeting_datetime, '%b %d, %Y %h:%i %p') AS request_datetime, " +
                                   "a.status, " +
                                   "IFNULL(a.faculty_remarks, '') AS faculty_remarks " +
                                   "FROM appointments a " +
                                   "INNER JOIN users u ON a.student_id = u.user_id " +
                                   "WHERE a.faculty_id = @facultyId";

                    if (!string.IsNullOrWhiteSpace(statusFilter) && statusFilter != "All")
                    {
                        query += " AND a.status = @status";
                    }

                    if (!string.IsNullOrWhiteSpace(search))
                    {
                        query += " AND (u.first_name LIKE @search OR u.last_name LIKE @search OR CONCAT(u.first_name, ' ', u.last_name) LIKE @search OR u.program_or_dept LIKE @search OR a.purpose LIKE @search)";
                    }

                    query += " ORDER BY a.meeting_datetime DESC";

                    using (MySqlCommand cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@facultyId", loggedInUser.UserId);

                        if (!string.IsNullOrWhiteSpace(statusFilter) && statusFilter != "All")
                        {
                            cmd.Parameters.AddWithValue("@status", statusFilter);
                        }

                        if (!string.IsNullOrWhiteSpace(search))
                        {
                            cmd.Parameters.AddWithValue("@search", "%" + search + "%");
                        }

                        using (MySqlDataAdapter da = new MySqlDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();
                            da.Fill(dt);

                            Requests.AutoGenerateColumns = false;
                            Req_ID.DataPropertyName = "appointment_id";
                            Sname.DataPropertyName = "student_name";
                            Subj.DataPropertyName = "program_or_dept";
                            Purp.DataPropertyName = "purpose";
                            D_and_T.DataPropertyName = "request_datetime";
                            Stat.DataPropertyName = "status";
                            FacultyRem.DataPropertyName = "faculty_remarks";
                            Requests.DataSource = dt;
                        }
                    }
                }

                UpdateDashboardCounts();
            }
            catch (ValidationException ex)
            {
                MessageBox.Show(ex.Message, "Check your entry", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception)
            {
                MessageBox.Show("Your meeting requests could not be loaded. Check your connection and click Refresh.", "Faculty dashboard", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void UpdateDashboardCounts()
        {
            if (loggedInUser == null)
            {
                return;
            }

            try
            {
                using (MySqlConnection conn = Connection.GetConnection())
                {
                    string query = "SELECT " +
                                   "COUNT(*) AS total_count, " +
                                   "COUNT(CASE WHEN status = 'Pending' THEN 1 END) AS pending_count, " +
                                   "COUNT(CASE WHEN status = 'Approved' THEN 1 END) AS approved_count, " +
                                   "COUNT(CASE WHEN status = 'Declined' THEN 1 END) AS declined_count, " +
                                   "COUNT(CASE WHEN status = 'Approved' AND DATE(meeting_datetime) = CURDATE() THEN 1 END) AS today_count, " +
                                   "COUNT(CASE WHEN status = 'Approved' AND meeting_datetime >= NOW() THEN 1 END) AS upcoming_count " +
                                   "FROM appointments WHERE faculty_id = @facultyId";

                    using (MySqlCommand cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@facultyId", loggedInUser.UserId);
                        using (MySqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                string total = reader["total_count"].ToString() ?? "0";
                                string pending = reader["pending_count"].ToString() ?? "0";
                                string approved = reader["approved_count"].ToString() ?? "0";
                                string declined = reader["declined_count"].ToString() ?? "0";
                                string today = reader["today_count"].ToString() ?? "0";
                                string upcoming = reader["upcoming_count"].ToString() ?? "0";

                                lblTotal.Text = total;
                                lblPendingTotal.Text = pending;
                                lblApprovedTotal.Text = approved;
                                lblDeclinedTotal.Text = declined;
                                lblTotalMeeting.Text = today;
                                lblTotalUpMeet.Text = upcoming;

                                label12.Text = total;
                                label13.Text = pending;
                                label14.Text = approved;
                                label15.Text = declined;
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
                MessageBox.Show("Your dashboard totals could not be loaded. Check your connection and click Refresh.", "Faculty dashboard", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ConfirmRequestAction(string status, string question)
        {
            var row = Requests.CurrentRow;
            if (row == null || !int.TryParse(row.Cells["Req_ID"].Value?.ToString(), out int id) || id <= 0)
            {
                MessageBox.Show("Select a meeting request from the list first.", "Choose a request", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                FacultyValidation.ValidateRequestAction(row.Cells["Stat"].Value?.ToString(), status);
            }
            catch (ValidationException ex)
            {
                MessageBox.Show(ex.Message, "Choose another request", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show(question, "Update meeting request", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                UpdateRequestStatus(id, status);
            }
        }

        private void UpdateRequestStatus(int appointmentId, string status)
        {
            if (loggedInUser == null)
            {
                return;
            }

            try
            {
                string expectedStatus = status == "Completed" ? "Approved" : "Pending";
                using (MySqlConnection conn = Connection.GetConnection())
                {
                    string query = "UPDATE appointments SET status = @status, is_student_notified = 0 " +
                                   "WHERE appointment_id = @id AND faculty_id = @facultyId AND status = @expectedStatus " +
                                   "AND (@status <> 'Approved' OR meeting_datetime > NOW()) " +
                                   "AND (@status <> 'Completed' OR COALESCE(meeting_end_datetime, DATE_ADD(meeting_datetime, INTERVAL 30 MINUTE)) <= NOW())";
                    using (MySqlCommand cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@status", status);
                        cmd.Parameters.AddWithValue("@id", appointmentId);
                        cmd.Parameters.AddWithValue("@facultyId", loggedInUser.UserId);
                        cmd.Parameters.AddWithValue("@expectedStatus", expectedStatus);
                        if (cmd.ExecuteNonQuery() != 1)
                        {
                            string message = status switch
                            {
                                "Approved" => "Only pending meetings that have not started can be approved.",
                                "Completed" => "Only approved meetings that have ended can be marked complete.",
                                _ => "Only pending requests can be declined."
                            };
                            MessageBox.Show($"{message} The list will refresh so you can check this request.", "Request unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            LoadRequests();
                            LoadHomePage();
                            return;
                        }
                    }
                }

                MessageBox.Show("Request status updated to " + status + "!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadRequests();
                LoadHomePage();
            }
            catch (Exception)
            {
                MessageBox.Show("The request update could not be confirmed. Refresh the list to check its status.", "Faculty dashboard", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void button2_Click(object? sender, EventArgs e)
        {
            ConfirmRequestAction("Approved", "Approve this meeting request?");
        }

        private void button3_Click(object? sender, EventArgs e)
        {
            ConfirmRequestAction("Declined", "Decline this meeting request?");
        }

        private void button4_Click(object? sender, EventArgs e)
        {
            ConfirmRequestAction("Completed", "Mark this meeting as completed?");
        }

        private void textBox3_TextChanged(object? sender, EventArgs e)
        {
            LoadRequests();
        }

        private void comboBox2_SelectedIndexChanged(object? sender, EventArgs e)
        {
            LoadRequests();
        }

        private void btnRefreshRequests_Click(object? sender, EventArgs e)
        {
            LoadRequests();
        }

        private void btnRefresh_Click(object? sender, EventArgs e)
        {
            LoadHomePage();
            LoadRequests();
        }

        private void LoadAvailability(string search = "")
        {
            if (loggedInUser == null)
            {
                return;
            }

            try
            {
                search = ValidationUtil.ValidateText(search, "Availability search", textBox2.MaxLength, required: false);
                using (MySqlConnection conn = Connection.GetConnection())
                {
                    string query = "SELECT availability_id, " +
                                   "days AS 'Day', " +
                                   "TIME_FORMAT(start_time, '%h:%i %p') AS 'Start Time', " +
                                   "TIME_FORMAT(end_time, '%h:%i %p') AS 'End Time', " +
                                   "location AS 'Location' " +
                                   "FROM faculty_availability " +
                                   "WHERE faculty_id = @facultyId";

                    if (!string.IsNullOrWhiteSpace(search))
                    {
                        query += " AND (days LIKE @search OR location LIKE @search)";
                    }

                    query += " ORDER BY FIELD(days, 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday'), start_time";

                    using (MySqlCommand cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@facultyId", loggedInUser.UserId);

                        if (!string.IsNullOrWhiteSpace(search))
                        {
                            cmd.Parameters.AddWithValue("@search", "%" + search.Trim() + "%");
                        }

                        using (MySqlDataAdapter da = new MySqlDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();
                            da.Fill(dt);
                            dataGridView1.DataSource = dt;

                            DataGridViewColumn? idColumn = dataGridView1.Columns["availability_id"];
                            if (idColumn != null)
                            {
                                idColumn.Visible = false;
                            }
                        }
                    }
                }
            }
            catch (ValidationException ex)
            {
                MessageBox.Show(ex.Message, "Check your entry", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception)
            {
                MessageBox.Show("Your consultation hours could not be loaded. Check your connection and click Refresh.", "Faculty dashboard", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (loggedInUser == null)
            {
                MessageBox.Show("Please log in first.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                TimeSpan startTime = new(dateTimePicker1.Value.Hour, dateTimePicker1.Value.Minute, 0);
                TimeSpan endTime = new(dateTimePicker3.Value.Hour, dateTimePicker3.Value.Minute, 0);
                var (day, location) = FacultyValidation.ValidateHours(comboBox1.SelectedItem as string,
                    startTime, endTime, textBox1.Text);

                using (MySqlConnection conn = Connection.GetConnection())
                {
                    using var transaction = conn.BeginTransaction(IsolationLevel.ReadCommitted);
                    // Serialize overlapping-hour checks for this faculty member.
                    using var lockFaculty = new MySqlCommand(
                        "SELECT user_id FROM users WHERE user_id = @facultyId AND is_active = 1 FOR UPDATE",
                        conn, transaction);
                    lockFaculty.Parameters.AddWithValue("@facultyId", loggedInUser.UserId);
                    if (lockFaculty.ExecuteScalar() == null)
                        throw new ValidationException("Sign in with an active faculty account before saving consultation hours.");

                    const string overlapQuery = "SELECT COUNT(*) FROM faculty_availability " +
                                                "WHERE faculty_id = @facultyId AND days = @days " +
                                                "AND availability_id <> @availabilityId " +
                                                "AND start_time < @endTime AND end_time > @startTime";
                    using (MySqlCommand overlapCmd = new MySqlCommand(overlapQuery, conn, transaction))
                    {
                        overlapCmd.Parameters.AddWithValue("@facultyId", loggedInUser.UserId);
                        overlapCmd.Parameters.AddWithValue("@days", day);
                        overlapCmd.Parameters.AddWithValue("@availabilityId", selectedAvailabilityId);
                        overlapCmd.Parameters.AddWithValue("@startTime", startTime.ToString(@"hh\:mm\:ss"));
                        overlapCmd.Parameters.AddWithValue("@endTime", endTime.ToString(@"hh\:mm\:ss"));
                        if (Convert.ToInt32(overlapCmd.ExecuteScalar()) > 0)
                        {
                            throw new ValidationException("These hours overlap an existing consultation slot. Edit that slot or choose a different time.");
                        }
                    }

                    bool adding = selectedAvailabilityId == -1;
                    string query = adding
                        ? "INSERT INTO faculty_availability (faculty_id, days, start_time, end_time, location) " +
                          "VALUES (@facultyId, @days, @startTime, @endTime, @location)"
                        : "UPDATE faculty_availability SET days = @days, start_time = @startTime, " +
                          "end_time = @endTime, location = @location WHERE availability_id = @id AND faculty_id = @facultyId";
                    using var cmd = new MySqlCommand(query, conn, transaction);
                    cmd.Parameters.AddWithValue("@facultyId", loggedInUser.UserId);
                    cmd.Parameters.AddWithValue("@days", day);
                    cmd.Parameters.AddWithValue("@startTime", startTime);
                    cmd.Parameters.AddWithValue("@endTime", endTime);
                    cmd.Parameters.AddWithValue("@location", location);
                    if (!adding)
                        cmd.Parameters.AddWithValue("@id", selectedAvailabilityId);

                    if (cmd.ExecuteNonQuery() != 1)
                        throw new ValidationException("This consultation slot is no longer available. Refresh the list and select a current slot.");

                    transaction.Commit();
                }

                MessageBox.Show("Your consultation hours have been saved.", "Consultation hours", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ClearAvailabilityInputs();
                LoadAvailability();
            }
            catch (ValidationException ex)
            {
                MessageBox.Show(ex.Message, "Check your entry", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception)
            {
                MessageBox.Show("Your consultation hours could not be confirmed. Refresh the list before trying again.", "Faculty dashboard", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void button1_Click_1(object sender, EventArgs e)
        {
            ClearAvailabilityInputs();
        }

        private void ClearAvailabilityInputs()
        {
            comboBox1.SelectedIndex = -1;
            dateTimePicker1.Value = DateTime.Today.AddHours(8);
            dateTimePicker3.Value = DateTime.Today.AddHours(9);
            textBox1.Clear();
            selectedAvailabilityId = -1;
            AddBTN.Text = "+ Add";
        }

        private void EditBTN_Click(object sender, EventArgs e)
        {
            var row = dataGridView1.CurrentRow;
            if (row == null || !int.TryParse(row.Cells["availability_id"].Value?.ToString(), out int id) || id <= 0)
            {
                MessageBox.Show("Select a consultation slot from the list, then click Edit.", "Choose a slot", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string day = row.Cells["Day"].Value?.ToString() ?? "";
            string location = row.Cells["Location"].Value?.ToString() ?? "";
            if (!comboBox1.Items.Contains(day) ||
                !TryReadSlotTime(row.Cells["Start Time"], out var start) ||
                !TryReadSlotTime(row.Cells["End Time"], out var end))
            {
                MessageBox.Show("The day or time for this slot could not be read. Refresh your hours and choose the slot again.", "Slot unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            selectedAvailabilityId = id;
            comboBox1.SelectedItem = day;
            dateTimePicker1.Value = start;
            dateTimePicker3.Value = end;
            textBox1.Text = location;
            AddBTN.Text = "Save";
        }

        private static bool TryReadSlotTime(DataGridViewCell cell, out DateTime time)
        {
            return DateTime.TryParseExact(cell.Value?.ToString(), "hh:mm tt",
                System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out time);
        }

        private void DeleteBTN_Click(object sender, EventArgs e)
        {
            if (loggedInUser == null)
            {
                MessageBox.Show("Please log in first.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var row = dataGridView1.CurrentRow;
            if (row == null || !int.TryParse(row.Cells["availability_id"].Value?.ToString(), out int id) || id <= 0)
            {
                MessageBox.Show("Select a consultation slot from the list, then click Delete.", "Choose a slot", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            DialogResult result = MessageBox.Show(
                "Are you sure you want to delete this schedule?",
                "Delete Confirmation",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (result == DialogResult.Yes)
            {
                try
                {
                    using (MySqlConnection conn = Connection.GetConnection())
                    {
                        string deleteQuery = "DELETE FROM faculty_availability WHERE availability_id = @id AND faculty_id = @facultyId";

                        using (MySqlCommand cmd = new MySqlCommand(deleteQuery, conn))
                        {
                            cmd.Parameters.AddWithValue("@id", id);
                            cmd.Parameters.AddWithValue("@facultyId", loggedInUser.UserId);

                            if (cmd.ExecuteNonQuery() != 1)
                            {
                                MessageBox.Show("This consultation slot has already been removed. Refresh the list to see your current hours.", "Slot unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                return;
                            }
                        }
                    }

                    MessageBox.Show("Consultation hours deleted successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    ClearAvailabilityInputs();
                    LoadAvailability();
                }
                catch (Exception)
                {
                    MessageBox.Show("The deletion could not be confirmed. Refresh your consultation hours before trying again.", "Faculty dashboard", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void SearchBTN_Click(object sender, EventArgs e)
        {
            LoadAvailability(textBox2.Text);
        }

        private void textBox2_TextChanged(object sender, EventArgs e)
        {
            LoadAvailability(textBox2.Text);
        }

        private void AvailabilityPage_Click(object sender, EventArgs e)
        {
            LoadAvailability();
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show(
                "Are you sure you want to log out?",
                "Log Out",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (result == DialogResult.Yes)
            {
                DialogResult = DialogResult.Retry;
                Close();
            }
        }

        private void Dashboard_FormClosed(object? sender, FormClosedEventArgs e)
        {
            if (Owner is LoginForm loginForm)
            {
                loginForm.DashboardClosed(this);
            }
        }

        private void tabRequest_Click(object sender, EventArgs e)
        {
            LoadRequests();
        }

        private void tabHome_Click(object sender, EventArgs e)
        {
            LoadHomePage();
        }

        private void pnlHeader_Paint(object sender, PaintEventArgs e)
        {

        }
    }
}
