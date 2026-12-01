using System.Data;
using DCSSMeetingScheduler.Shared;
using MySqlConnector;

namespace DCSSMeetingScheduler.Forms.Student
{
    public partial class StudentForm : Form {
        private User? loggedUser = null;
        private bool isLoggingOut = false;

        public StudentForm() {
            InitializeComponent();
        }

        public StudentForm(User user) {
            InitializeComponent();
            loggedUser = user;
        }

        private void Student_Load(object sender, EventArgs e) {
            if (loggedUser == null || loggedUser.UserId <= 0 || !loggedUser.IsActive || loggedUser.Role != UserRole.Student) {
                MessageBox.Show("Please sign in with an active student account to open the student dashboard.", "Sign in required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                DialogResult = DialogResult.Retry;
                Close();
                return;
            }

            UpdateBookingDates();
            dtpMeetingDate.Value = DateTime.Today;
            dtpStartTime.Value = DateTime.Today.AddHours(9);
            dtpEndTime.Value = DateTime.Today.AddHours(10);

            LoadKPI();
            LoadNotifications();
            LoadMeetingRequests();
            LoadFaculty();
            LoadStudentProfile();
            InitializeSettings();
        }

        private void LoadKPI() {
            User? currentUser = loggedUser;
            if (currentUser == null) {
                return;
            }

            string kpiQuery = "SELECT COUNT(*) AS TotalCount, COUNT(CASE WHEN status = 'Approved' THEN 1 END) AS ApprovedCount, COUNT(CASE WHEN status = 'Pending' THEN 1 END) AS PendingCount, COUNT(CASE WHEN status = 'Completed' THEN 1 END) AS CompletedCount FROM appointments WHERE student_id = @StudentId";
            try {
                using (MySqlConnection conn = Connection.GetConnection()) {
                    using (MySqlCommand cmd = new MySqlCommand(kpiQuery, conn)) {
                        cmd.Parameters.AddWithValue("@StudentId", currentUser.UserId);
                        using (MySqlDataReader reader = cmd.ExecuteReader()) {
                            if (reader.Read()) {
                                lblTotalCount.Text = reader["TotalCount"].ToString();
                                lblApprovedCount.Text = reader["ApprovedCount"].ToString();
                                lblPendingCount.Text = reader["PendingCount"].ToString();
                                lblCompletedCount.Text = reader["CompletedCount"].ToString();
                            }
                        }
                    }
                }
            } catch (Exception) {
                MessageBox.Show("Your meeting totals could not be loaded. Check your connection and refresh the dashboard.", "Dashboard totals", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadNotifications() {
            User? currentUser = loggedUser;
            if (currentUser == null) {
                pnlNotification.Visible = false;
                return;
            }

            string notificationQuery = "SELECT a.appointment_id, CONCAT(u.first_name, ' ', u.last_name) AS faculty_name, a.status, a.faculty_remarks FROM appointments a INNER JOIN users u ON u.user_id = a.faculty_id WHERE a.student_id = @StudentId AND a.is_student_notified = 0 ORDER BY a.updated_at DESC";

            try {
                using (MySqlConnection conn = Connection.GetConnection()) {
                    using (MySqlCommand cmd = new MySqlCommand(notificationQuery, conn)) {
                        cmd.Parameters.AddWithValue("@StudentId", currentUser.UserId);
                        using (MySqlDataReader reader = cmd.ExecuteReader()) {
                            int unreadCount = 0;
                            string latestFacultyName = "";
                            string latestStatus = "";
                            string latestRemarks = "";

                            while (reader.Read()) {
                                if (unreadCount == 0) {
                                    latestFacultyName = reader["faculty_name"].ToString() ?? "";
                                    latestStatus = reader["status"].ToString() ?? "";
                                    int remarksOrdinal = reader.GetOrdinal("faculty_remarks");
                                    if (!reader.IsDBNull(remarksOrdinal)) {
                                        latestRemarks = reader.GetString(remarksOrdinal);
                                    }
                                }
                                unreadCount++;
                            }

                            if (unreadCount > 0) {
                                pnlNotification.Visible = saved.Status;
                                btnMarkAsRead.Enabled = true;

                                if (unreadCount == 1) {
                                    string message = "Your meeting request with " + latestFacultyName + " has been " + latestStatus + ".";
                                    if (!string.IsNullOrEmpty(latestRemarks)) {
                                        message += " Remarks: " + latestRemarks;
                                    }
                                    lblNotification.Text = message;
                                } else {
                                    lblNotification.Text = "You have " + unreadCount + " new meeting updates. Latest: Meeting with " + latestFacultyName + " was " + latestStatus + ".";
                                }
                            } else {
                                pnlNotification.Visible = false;
                                btnMarkAsRead.Enabled = false;
                            }
                        }
                    }
                }
            } catch (MySqlException) {
                lblNotification.Text = "Meeting updates could not be loaded. Check your connection and click Refresh.";
                pnlNotification.Visible = saved.Status;
                btnMarkAsRead.Enabled = false;
            }
        }

        private void btnMarkAsRead_Click(object? sender, EventArgs e) {
            User? currentUser = loggedUser;
            if (currentUser == null) {
                return;
            }

            try {
                using (MySqlConnection conn = Connection.GetConnection()) {
                    string updateQuery = "UPDATE appointments SET is_student_notified = 1 WHERE student_id = @StudentId AND is_student_notified = 0";
                    using (MySqlCommand cmd = new MySqlCommand(updateQuery, conn)) {
                        cmd.Parameters.AddWithValue("@StudentId", currentUser.UserId);
                        int count = cmd.ExecuteNonQuery();
                        MessageBox.Show(count == 0 ? "You have no unread meeting updates." : "Notifications marked as read.", "Notifications", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }

                LoadNotifications();
            } catch (Exception) {
                MessageBox.Show("Your notifications could not be updated. Check your connection and try again.", "Notifications", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadMeetingRequests() {
            User? currentUser = loggedUser;
            if (currentUser == null) {
                return;
            }

            string loadRequestsQuery = "SELECT a.appointment_id, CONCAT(u.first_name, ' ', u.last_name) AS faculty_name, DATE_FORMAT(a.meeting_datetime, '%b %d, %Y') AS meeting_date, DATE_FORMAT(a.meeting_datetime, '%h:%i %p') AS start_time, IFNULL(DATE_FORMAT(a.meeting_end_datetime, '%h:%i %p'), 'N/A') AS end_time, a.purpose, a.status, IFNULL(a.faculty_remarks, '') AS faculty_remarks FROM appointments a INNER JOIN users u ON u.user_id = a.faculty_id WHERE a.student_id = @StudentId ORDER BY a.meeting_datetime DESC";

            try {
                using (MySqlConnection conn = Connection.GetConnection()) {
                    using (MySqlCommand cmd = new MySqlCommand(loadRequestsQuery, conn)) {
                        cmd.Parameters.AddWithValue("@StudentId", currentUser.UserId);
                        using (MySqlDataReader reader = cmd.ExecuteReader()) {
                            DataTable table = new DataTable();
                            table.Load(reader);
                            dgvMyRequests.DataSource = table;
                        }
                    }
                }
            } catch (Exception) {
                MessageBox.Show("Your meeting requests could not be loaded. Check your connection and click Refresh.", "Meeting requests", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancelRequest_Click(object? sender, EventArgs e) {
            User? currentUser = loggedUser;
            if (currentUser == null) {
                MessageBox.Show("Please log in first.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataGridViewRow? selectedRow = dgvMyRequests.CurrentRow;
            if (selectedRow == null || selectedRow.IsNewRow) {
                MessageBox.Show("Please select a meeting request to cancel.", "Selection Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!int.TryParse(selectedRow.Cells["request_id"].Value?.ToString(), out int appointmentId) || appointmentId <= 0) {
                MessageBox.Show("Refresh the list, then select the meeting you want to cancel.", "Select a request", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try {
                StudentValidation.ValidateCancellation(selectedRow.Cells["status"].Value?.ToString());
            } catch (ValidationException ex) {
                MessageBox.Show(ex.Message, "Cancel request", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            DialogResult confirmation = MessageBox.Show("Are you sure you want to cancel this meeting request?", "Confirm Cancellation", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirmation != DialogResult.Yes) {
                return;
            }

            try {
                using (MySqlConnection conn = Connection.GetConnection())
                using (MySqlTransaction tx = conn.BeginTransaction()) {
                    using (var lockCmd = new MySqlCommand("SELECT role, is_active FROM users WHERE user_id = @StudentId FOR UPDATE", conn, tx)) {
                        lockCmd.Parameters.AddWithValue("@StudentId", currentUser.UserId);
                        using var reader = lockCmd.ExecuteReader();
                        if (!reader.Read() || !reader.GetBoolean("is_active") || reader.GetString("role") != "Student") {
                            MessageBox.Show("Your student account has changed. Sign in again or ask an administrator for help.", "Unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                    }

                    string cancelQuery = "UPDATE appointments SET status = 'Cancelled', is_faculty_notified = 0 WHERE appointment_id = @appointmentId AND student_id = @studentId AND status IN ('Pending', 'Approved') AND meeting_datetime > NOW()";
                    using (MySqlCommand cmd = new MySqlCommand(cancelQuery, conn, tx)) {
                        cmd.Parameters.AddWithValue("@appointmentId", appointmentId);
                        cmd.Parameters.AddWithValue("@studentId", currentUser.UserId);
                        if (cmd.ExecuteNonQuery() != 1) {
                            tx.Rollback();
                            MessageBox.Show("This request cannot be cancelled. It may have changed, already started, or be unavailable.", "Cannot Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            LoadKPI();
                            LoadMeetingRequests();
                            return;
                        }
                    }

                    tx.Commit();
                }

                MessageBox.Show("Meeting request cancelled successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadKPI();
                LoadMeetingRequests();
                LoadNotifications();
            } catch (Exception) {
                MessageBox.Show("We could not confirm the cancellation. Refresh your meeting requests to check the status.", "Cancel request", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool LoadFaculty() {
            string facultyQuery = "SELECT user_id, CONCAT(first_name, ' ', last_name) AS faculty_name FROM users WHERE role = 'Faculty' AND is_active = 1 ORDER BY last_name, first_name, user_id";
            DataTable facultyTable = new DataTable();

            try {
                using (MySqlConnection conn = Connection.GetConnection()) {
                    using (MySqlCommand cmd = new MySqlCommand(facultyQuery, conn)) {
                        using (MySqlDataReader reader = cmd.ExecuteReader()) {
                            facultyTable.Load(reader);
                        }
                    }
                }

                cmbFaculty.DisplayMember = "faculty_name";
                cmbFaculty.ValueMember = "user_id";
                cmbFaculty.DataSource = facultyTable;

                if (facultyTable.Rows.Count == 0) dgvFacultyHours.Rows.Clear();
                return true;
            } catch (Exception) {
                MessageBox.Show("The faculty list could not be loaded. Check your connection and click Refresh on the meeting form.", "Faculty list", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private void cmbFaculty_SelectedIndexChanged(object? sender, EventArgs e) {
            LoadAvailabilityHours();
        }

        private void btnRefreshRequests_Click(object? sender, EventArgs e) {
            LoadMeetingRequests();
            LoadKPI();
            LoadNotifications();
        }

        private void btnRefreshHours_Click(object? sender, EventArgs e) {
            if (cmbFaculty.SelectedItem == null) {
                if (LoadFaculty() && cmbFaculty.Items.Count == 0)
                    MessageBox.Show("There are no faculty members to choose from yet. Please check again later.", "Consultation hours", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            LoadAvailabilityHours();
        }

        private void LoadAvailabilityHours() {
            dgvFacultyHours.Rows.Clear();

            DataRowView? selectedFaculty = cmbFaculty.SelectedItem as DataRowView;
            if (selectedFaculty == null) {
                return;
            }

            string query = "SELECT days, start_time, end_time, location FROM faculty_availability WHERE faculty_id = @FacultyId ORDER BY FIELD(days, 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday'), start_time";

            try {
                using (MySqlConnection conn = Connection.GetConnection()) {
                    using (MySqlCommand cmd = new MySqlCommand(query, conn)) {
                        cmd.Parameters.AddWithValue("@FacultyId", selectedFaculty["user_id"]);
                        using (MySqlDataReader reader = cmd.ExecuteReader()) {
                            while (reader.Read()) {
                                DateTime startTime = DateTime.Today.Add(reader.GetTimeSpan("start_time"));
                                DateTime endTime = DateTime.Today.Add(reader.GetTimeSpan("end_time"));
                                double firstBookableMinute = StudentValidation.FirstBookableMinute(startTime.TimeOfDay);
                                if (firstBookableMinute >= Math.Floor(endTime.TimeOfDay.TotalMinutes))
                                    continue;
                                string location = "";
                                int locationOrdinal = reader.GetOrdinal("location");
                                if (!reader.IsDBNull(locationOrdinal)) {
                                    location = reader.GetString(locationOrdinal);
                                }

                                dgvFacultyHours.Rows.Add(
                                    reader.GetString("days"),
                                    startTime,
                                    endTime,
                                    location
                                );
                            }
                        }
                    }
                }
            } catch (MySqlException) {
                dgvFacultyHours.Rows.Clear();
                MessageBox.Show("The consultation hours could not be loaded. Check your connection and click Refresh.", "Consultation hours", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateBookingDates() {
            DateTime today = DateTime.Today;
            dtpMeetingDate.MaxDate = today.AddDays(StudentValidation.BookingWindowDays);
            dtpMeetingDate.MinDate = today;
        }

        private void ApplyConsultationHours(object? sender, DataGridViewCellEventArgs e) {
            if (e.RowIndex < 0 || e.RowIndex >= dgvFacultyHours.Rows.Count)
                return;

            DataGridViewRow row = dgvFacultyHours.Rows[e.RowIndex];
            if (!Enum.TryParse(row.Cells["colDay"].Value as string, out DayOfWeek day)
                || row.Cells["colStartTime"].Value is not DateTime opening
                || row.Cells["colEndTime"].Value is not DateTime closing)
                return;

            UpdateBookingDates();
            if (loggedUser == null || cmbFaculty.SelectedItem is not DataRowView faculty) return;
            try {
                int facultyId = Convert.ToInt32(faculty["user_id"]);
                var now = DateTime.Now;
                var date = now.Date.AddDays(((int)day - (int)now.DayOfWeek + 7) % 7);
                using var conn = Connection.GetConnection();
                using var transaction = conn.BeginTransaction();
                var room = DesktopSchedule.RoomForMeeting(conn, transaction, facultyId, date.Add(opening.TimeOfDay), date.Add(closing.TimeOfDay));
                var busy = DesktopSchedule.BusyTimes(conn, transaction, loggedUser.UserId, facultyId, room, now, now.Date.AddDays(StudentValidation.BookingWindowDays + 1));
                var suggestion = StudentValidation.SuggestTime(day, opening.TimeOfDay, closing.TimeOfDay, now, busy);
                transaction.Commit();
                if (suggestion == null) {
                    MessageBox.Show("These hours have no remaining openings in the booking window.");
                    return;
                }
                dtpMeetingDate.Value = suggestion.Value.Start.Date;
                dtpStartTime.Value = suggestion.Value.Start;
                dtpEndTime.Value = suggestion.Value.End;
            } catch (ValidationException ex) {
                MessageBox.Show(ex.Message, "Consultation hours");
            } catch (MySqlException) {
                MessageBox.Show("Available times could not be loaded. Refresh the consultation hours and try again.");
            }
        }

        private void btnSubmitRequest_Click(object sender, EventArgs e) {
            User? currentUser = loggedUser;
            if (currentUser == null) {
                MessageBox.Show("Please log in before submitting a request.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataRowView? selectedFaculty = cmbFaculty.SelectedItem as DataRowView;
            if (selectedFaculty == null || !int.TryParse(selectedFaculty["user_id"]?.ToString(), out int facultyId) || facultyId <= 0) {
                MessageBox.Show("Choose a faculty member. If the list is empty, click Refresh to reload it.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbFaculty.Focus();
                return;
            }

            string purpose;
            try {
                purpose = ValidationUtil.ValidateText(txtPurposeOfTheMeeting.Text, "Consultation purpose", 255, required: true);
            } catch (ValidationException ex) {
                MessageBox.Show(ex.Message, "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPurposeOfTheMeeting.Focus();
                return;
            }

            DateTime meetingDate = dtpMeetingDate.Value.Date;
            DateTime meetingStart = meetingDate.AddHours(dtpStartTime.Value.Hour).AddMinutes(dtpStartTime.Value.Minute);
            DateTime meetingEnd = meetingDate.AddHours(dtpEndTime.Value.Hour).AddMinutes(dtpEndTime.Value.Minute);

            Control timeField = dtpMeetingDate.Value.Date == DateTime.Today ? dtpStartTime : dtpMeetingDate;
            try {
                StudentValidation.ValidateStart(meetingStart, DateTime.Now);
                timeField = dtpEndTime;
                StudentValidation.ValidateEnd(meetingStart, meetingEnd);
            } catch (ValidationException ex) {
                MessageBox.Show(ex.Message, "Check meeting time", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                timeField.Focus();
                return;
            }

            bool extended = (meetingEnd - meetingStart).TotalMinutes > StudentValidation.StandardMinutes;
            string hold = extended ? "\nThis extended request reserves the faculty member and room only after approval." : "";
            if (MessageBox.Show(this, $"Request {meetingStart:dddd, MMMM d, yyyy} from {meetingStart:t} to {meetingEnd:t}?{hold}",
                "Confirm consultation", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            btnSubmitRequest.Enabled = false;

            try {
                using (MySqlConnection conn = Connection.GetConnection()) {
                    using (MySqlTransaction transaction = conn.BeginTransaction(IsolationLevel.ReadCommitted)) {
                        DesktopSchedule.Lock(conn, transaction);
                        string lockQuery = "SELECT user_id, role, is_active FROM users WHERE user_id IN (@StudentId, @FacultyId) ORDER BY user_id FOR UPDATE";
                        using (MySqlCommand cmd = new MySqlCommand(lockQuery, conn, transaction)) {
                            cmd.Parameters.AddWithValue("@StudentId", currentUser.UserId);
                            cmd.Parameters.AddWithValue("@FacultyId", facultyId);
                            bool studentOk = false;
                            bool facultyOk = false;
                            using (MySqlDataReader reader = cmd.ExecuteReader()) {
                                while (reader.Read()) {
                                    int uid = reader.GetInt32("user_id");
                                    string role = reader.GetString("role");
                                    bool active = reader.GetBoolean("is_active");
                                    if (!active) continue;
                                    if (uid == currentUser.UserId && role == "Student") studentOk = true;
                                    if (uid == facultyId && role == "Faculty") facultyOk = true;
                                }
                            }
                            if (!studentOk || !facultyOk) {
                                transaction.Rollback();
                                MessageBox.Show(!studentOk ? "Your student account has changed. Sign in again." : "This faculty member is no longer available. Choose another faculty member.", "Unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                return;
                            }
                        }

                        string availabilityQuery = "SELECT COUNT(*) FROM faculty_availability f INNER JOIN users u ON u.user_id = f.faculty_id WHERE f.faculty_id = @FacultyId AND u.role = 'Faculty' AND u.is_active = 1 AND f.days = @Day AND f.start_time <= @LatestOpening AND f.end_time >= @EndTime";
                        using (MySqlCommand cmd = new MySqlCommand(availabilityQuery, conn, transaction)) {
                            cmd.Parameters.AddWithValue("@FacultyId", facultyId);
                            cmd.Parameters.AddWithValue("@Day", meetingDate.DayOfWeek.ToString());
                            cmd.Parameters.AddWithValue("@LatestOpening", meetingStart.TimeOfDay - TimeSpan.FromMinutes(StudentValidation.StartOffsetMinutes));
                            cmd.Parameters.AddWithValue("@EndTime", meetingEnd.TimeOfDay);
                            if (Convert.ToInt64(cmd.ExecuteScalar()) == 0) {
                                transaction.Rollback();
                                MessageBox.Show("Choose a consultation day from the list. Start at least one minute after the posted start time and finish by the posted end time.", "Unavailable time", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                return;
                            }
                        }

                        var room = DesktopSchedule.RoomForMeeting(conn, transaction, facultyId, meetingStart, meetingEnd);
                        if (DesktopSchedule.BusyTimes(conn, transaction, currentUser.UserId, facultyId, room, meetingStart, meetingEnd).Count > 0)
                            throw new ValidationException("The student, faculty member, or consultation room is already booked. Choose another time.");

                        string insertQuery = "INSERT INTO appointments (student_id, faculty_id, meeting_datetime, meeting_end_datetime, purpose, reserved_room, status, is_student_notified, is_faculty_notified) VALUES (@StudentId, @FacultyId, @MeetingStart, @MeetingEnd, @Purpose, @room, 'Pending', 1, 0)";
                        using (MySqlCommand cmd = new MySqlCommand(insertQuery, conn, transaction)) {
                            cmd.Parameters.AddWithValue("@StudentId", currentUser.UserId);
                            cmd.Parameters.AddWithValue("@FacultyId", facultyId);
                            cmd.Parameters.AddWithValue("@MeetingStart", meetingStart);
                            cmd.Parameters.AddWithValue("@MeetingEnd", meetingEnd);
                            cmd.Parameters.AddWithValue("@Purpose", purpose);
                            cmd.Parameters.AddWithValue("@room", (object?)room ?? DBNull.Value);
                            cmd.ExecuteNonQuery();
                        }

                        transaction.Commit();
                    }
                }
            } catch (MySqlException) {
                MessageBox.Show("We could not confirm that your request was saved. Refresh your meeting requests before trying again.", "Meeting request", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            } catch (ValidationException ex) {
                MessageBox.Show(ex.Message, "Meeting request");
                return;
            } finally {
                btnSubmitRequest.Enabled = true;
            }

            txtPurposeOfTheMeeting.Clear();
            MessageBox.Show("Meeting request submitted successfully. It is pending faculty approval.", "Request Submitted", MessageBoxButtons.OK, MessageBoxIcon.Information);

            try {
                LoadKPI();
                LoadMeetingRequests();
                LoadNotifications();
                tabStudent.SelectedIndex = 0;
            } catch (MySqlException) {
                MessageBox.Show("Your request was saved. Click Refresh on the dashboard to see it.", "Refresh Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void LoadStudentProfile() {
            User? currentUser = loggedUser;
            if (currentUser == null) {
                return;
            }

            txtStudentName.Text = currentUser.FirstName + " " + currentUser.LastName;
            txtStudentId.Text = currentUser.IdNumber;
            txtStudentEmail.Text = currentUser.UeEmail;
            txtStudentProgram.Text = currentUser.ProgramOrDept;
            txtStudentEmail.ReadOnly = true;

            if (cmbYearLevel.SelectedIndex < 0) {
                cmbYearLevel.SelectedIndex = 0;
            }
        }

        private void btnSaveSettings_Click(object? sender, EventArgs e) {
            User? currentUser = loggedUser;
            if (currentUser == null) {
                MessageBox.Show("Please log in first.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string firstName;
            string lastName;
            string idNumber;
            string program;
            int year;
            string section;
            Control field = txtStudentName;
            try {
                (firstName, lastName) = ValidationUtil.SplitFullName(txtStudentName.Text);
                field = txtStudentId;
                idNumber = ValidationUtil.ValidateText(txtStudentId.Text, "ID number", 20, required: false);
                field = txtStudentProgram;
                program = ValidationUtil.ValidateText(txtStudentProgram.Text, "Program", 50, required: false);
                field = cmbYearLevel;
                year = StudentValidation.ValidateYear(cmbYearLevel.SelectedIndex, cmbYearLevel.Items.Count);
                field = textBox1;
                section = StudentValidation.ValidateSection(textBox1.Text);
            } catch (ValidationException ex) {
                MessageBox.Show(ex.Message, "Check your profile", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                field.Focus();
                return;
            }

            try {
                using (MySqlConnection conn = Connection.GetConnection())
                using (MySqlTransaction tx = conn.BeginTransaction()) {
                    using (var lockCmd = new MySqlCommand("SELECT role, is_active FROM users WHERE user_id = @userId FOR UPDATE", conn, tx)) {
                        lockCmd.Parameters.AddWithValue("@userId", currentUser.UserId);
                        using var reader = lockCmd.ExecuteReader();
                        if (!reader.Read() || !reader.GetBoolean("is_active") || reader.GetString("role") != "Student") {
                            MessageBox.Show("Your student account has changed. Sign in again or ask an administrator for help.", "Unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                    }

                    string updateQuery = "UPDATE users SET first_name = @firstName, last_name = @lastName, id_number = @idNumber, program_or_dept = @program WHERE user_id = @userId";
                    using (MySqlCommand cmd = new MySqlCommand(updateQuery, conn, tx)) {
                        cmd.Parameters.AddWithValue("@firstName", firstName);
                        cmd.Parameters.AddWithValue("@lastName", lastName);
                        cmd.Parameters.AddWithValue("@idNumber", string.IsNullOrEmpty(idNumber) ? (object)DBNull.Value : idNumber);
                        cmd.Parameters.AddWithValue("@program", string.IsNullOrEmpty(program) ? (object)DBNull.Value : program);
                        cmd.Parameters.AddWithValue("@userId", currentUser.UserId);
                        cmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                }

                currentUser.FirstName = firstName;
                currentUser.LastName = lastName;
                currentUser.IdNumber = idNumber;
                currentUser.ProgramOrDept = program;

                if (!SaveProfilePreferences(year, section)) return;
                MessageBox.Show("Profile saved successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            } catch (Exception) {
                MessageBox.Show("We could not confirm your profile changes. Check your connection and try again.", "Student profile", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancelSettings_Click(object? sender, EventArgs e) {
            LoadStudentProfile();
            RestoreProfilePreferences();
            MessageBox.Show("Changes reverted.", "Cancelled", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void Dashboard_FormClosed(object? sender, FormClosedEventArgs e) {
            if (Owner is LoginForm loginForm)
                loginForm.DashboardClosed(this);
        }

        private void btnLogout_Click(object? sender, EventArgs e) {
            DialogResult result = MessageBox.Show("Are you sure you want to log out?", "Log Out", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result == DialogResult.Yes) {
                isLoggingOut = true;
                DialogResult = DialogResult.Retry;
                Close();
            }
        }

        private void StudentForm_FormClosed(object? sender, FormClosedEventArgs e) {
            if (isLoggingOut == false) {
                // The login form owns the application lifetime.
            }
        }

        private void tabPage3_Click(object sender, EventArgs e) {
        }

        private void label3_Click(object sender, EventArgs e) {
        }

        private void label3_Click_1(object sender, EventArgs e) {
        }

        private void label4_Click(object sender, EventArgs e) {
        }

        private void label1_Click(object sender, EventArgs e) {
        }

        private void label6_Click(object sender, EventArgs e) {
        }

        private void label7_Click(object sender, EventArgs e) {
        }

        private void label8_Click(object sender, EventArgs e) {
        }

        private void label9_Click(object sender, EventArgs e) {
        }

        private void label10_Click(object sender, EventArgs e) {
        }

        private void dgvMyRequests_CellContentClick(object sender, DataGridViewCellEventArgs e) {
        }

        private void pnlHomeTitle_Paint(object sender, PaintEventArgs e) {
        }

        private void tabPage2_Click(object sender, EventArgs e) {
        }

        private void tabPage2_Click_1(object sender, EventArgs e) {
        }

        private void pblHeader_Paint(object sender, PaintEventArgs e) {
        }

        private void pnlProfile_Paint(object sender, PaintEventArgs e) {
        }

        private void pnlStudentProfile_Paint(object sender, PaintEventArgs e) {
        }

        private void tableLayoutPanel2_Paint(object sender, PaintEventArgs e) {
        }

        private void pnlAccountSettings_Paint(object sender, PaintEventArgs e) {

        }

        private void pnlPreferences_Paint(object sender, PaintEventArgs e) {

        }

        private void dtpStartTime_ValueChanged(object sender, EventArgs e) {

        }

        private void tabPage3_Click_1(object sender, EventArgs e) {

        }
    }
}

