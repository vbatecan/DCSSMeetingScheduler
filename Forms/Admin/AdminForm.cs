using DCSSMeetingScheduler.Shared;
using MySqlConnector;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace DCSSMeetingScheduler.Admin {
    public partial class AdminForm : Form
    {

        private bool resettingFilters;
        private readonly User? signedInUser;

        public AdminForm()
        {
            InitializeComponent();
        }

        public AdminForm(User user) : this()
        {
            signedInUser = user;
            if (user != null)
            {
                lblGreeting.Text = "Welcome " + user.FirstName + " " + user.LastName;
            }
        }

        private void AdminForm_Load(object sender, EventArgs e)
        {
            if (signedInUser == null || signedInUser.UserId <= 0 || !signedInUser.IsActive || signedInUser.Role != UserRole.Admin)
            {
                MessageBox.Show(this, "Sign in with an active administrator account to manage users and appointments.",
                    "Administrator sign-in required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                DialogResult = DialogResult.Retry;
                Close();
                return;
            }

            cmbFilterStatus.SelectedIndex = 0;
            LoadDashboardStatistics();
            LoadUsers();
        }

        private void LoadDashboardStatistics()
        {
            try
            {
                using (MySqlConnection conn = Connection.GetConnection())
                {
                    string facultyQuery = "SELECT COUNT(*) FROM users WHERE role = 'Faculty'";
                    using (MySqlCommand facultyCmd = new MySqlCommand(facultyQuery, conn))
                    {
                        int facultyCount = Convert.ToInt32(facultyCmd.ExecuteScalar());
                        lblFacultyCount.Text = facultyCount.ToString();
                    }

                    string studentQuery = "SELECT COUNT(*) FROM users WHERE role = 'Student'";
                    using (MySqlCommand studentCmd = new MySqlCommand(studentQuery, conn))
                    {
                        int studentCount = Convert.ToInt32(studentCmd.ExecuteScalar());
                        lblStudentsCount.Text = studentCount.ToString();
                    }

                    string meetingsQuery = "SELECT COUNT(*) FROM appointments";
                    using (MySqlCommand meetingsCmd = new MySqlCommand(meetingsQuery, conn))
                    {
                        int meetingsCount = Convert.ToInt32(meetingsCmd.ExecuteScalar());
                        lblMeetingsCount.Text = meetingsCount.ToString();
                    }

                    string pendingQuery = "SELECT COUNT(*) FROM appointments WHERE status = 'Pending'";
                    using (MySqlCommand pendingCmd = new MySqlCommand(pendingQuery, conn))
                    {
                        int pendingCount = Convert.ToInt32(pendingCmd.ExecuteScalar());
                        lblPendingCount.Text = pendingCount.ToString();
                    }
                }
            }
            catch (Exception)
            {
                MessageBox.Show("We couldn't load the dashboard totals. Check your connection and click Refresh.", "Dashboard unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void LoadAppointments()
        {
            if (!TryReadSearch(txtSearchAppointment, out string searchKeyword))
                return;

            try
            {
                string statusFilter = ValidationUtil.ValidateChoice(cmbFilterStatus.Text, "Appointment status", AdminValidation.AppointmentStatuses);
                using (MySqlConnection conn = Connection.GetConnection())
                {
                    string query = "SELECT a.appointment_id AS 'ID', " +
                                   "CONCAT(s.first_name, ' ', s.last_name) AS 'Student', " +
                                   "CONCAT(f.first_name, ' ', f.last_name) AS 'Faculty', " +
                                   "a.meeting_datetime AS 'Date & Time', " +
                                   "a.purpose AS 'Purpose', " +
                                   "a.status AS 'Status', " +
                                   "a.faculty_remarks AS 'Faculty Remarks', " +
                                   "a.created_at AS 'Created At' " +
                                   "FROM appointments a " +
                                   "INNER JOIN users s ON a.student_id = s.user_id " +
                                   "INNER JOIN users f ON a.faculty_id = f.user_id ";

                    if (!string.IsNullOrWhiteSpace(statusFilter) && statusFilter != "All")
                    {
                        query += " AND a.status = @status";
                    }

                    if (!string.IsNullOrWhiteSpace(searchKeyword))
                    {
                        query += " AND (s.first_name LIKE @search OR s.last_name LIKE @search OR CONCAT(s.first_name, ' ', s.last_name) LIKE @search OR f.first_name LIKE @search OR f.last_name LIKE @search OR CONCAT(f.first_name, ' ', f.last_name) LIKE @search OR a.purpose LIKE @search)";
                    }

                    query += " ORDER BY a.meeting_datetime DESC";

                    using (MySqlCommand cmd = new MySqlCommand(query, conn))
                    {
                        if (!string.IsNullOrWhiteSpace(statusFilter) && statusFilter != "All")
                        {
                            cmd.Parameters.AddWithValue("@status", statusFilter);
                        }

                        if (!string.IsNullOrWhiteSpace(searchKeyword))
                        {
                            cmd.Parameters.AddWithValue("@search", "%" + searchKeyword.Trim() + "%");
                        }

                        using (MySqlDataAdapter da = new MySqlDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();
                            da.Fill(dt);
                            dgvAppointments.DataSource = dt;
                        }
                    }
                }
            }
            catch (ValidationException ex)
            {
                MessageBox.Show(ex.Message, "Choose an appointment status", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbFilterStatus.Focus();
            }
            catch (Exception)
            {
                MessageBox.Show("We couldn't load the appointments. Check your connection and click Refresh.", "Appointments unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void btnRefreshHome_Click(object sender, EventArgs e)
        {
            LoadDashboardStatistics();
            LoadAppointments();
        }

        private void cmbFilterStatus_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!resettingFilters)
                LoadAppointments();
        }

        private void btnSearchAppointment_Click(object sender, EventArgs e)
        {
            LoadAppointments();
        }

        private void txtSearchAppointment_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                btnSearchAppointment_Click(sender, e);
            }
        }

        private void txtSearchAppointment_TextChanged(object sender, EventArgs e)
        {
            if (!resettingFilters && string.IsNullOrWhiteSpace(txtSearchAppointment.Text))
            {
                LoadAppointments();
            }
        }

        private void btnResetAppointmentFilter_Click(object sender, EventArgs e)
        {
            resettingFilters = true;
            txtSearchAppointment.Clear();
            cmbFilterStatus.SelectedIndex = 0;
            resettingFilters = false;
            LoadAppointments();
        }

        private void tabControl1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (tabControl1.SelectedTab == tabHome)
            {
                LoadDashboardStatistics();
                LoadAppointments();
            }
            else if (tabControl1.SelectedTab == tabUsers)
            {
                LoadUsers();
            }
        }

        private void LoadUsers()
        {
            if (!TryReadSearch(txtSearchName, out string searchKeyword))
                return;

            try
            {
                using (MySqlConnection conn = Connection.GetConnection())
                {
                    DataTable faculty = LoadUsersByRole(conn, "Faculty", searchKeyword, chkRetired.Checked);
                    faculty.Columns.Add("ApproveAction", typeof(string));
                    faculty.Columns.Add("DeclineAction", typeof(string));
                    foreach (DataRow row in faculty.Rows)
                    {
                        bool isActive = Convert.ToBoolean(row["is_active"]);
                        row["ApproveAction"] = isActive ? string.Empty : "Approve";
                        row["DeclineAction"] = isActive ? string.Empty : "Decline";
                    }

                    dgvFaculty.DataSource = faculty;
                    dgvStudents.DataSource = LoadUsersByRole(conn, "Student", searchKeyword, chkRetired.Checked);
                }
            }
            catch (Exception)
            {
                MessageBox.Show("We couldn't load the accounts. Check your connection and click Refresh.", "User list unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static DataTable LoadUsersByRole(MySqlConnection conn, string role, string searchKeyword, bool retired)
        {
            string query = "SELECT user_id, ue_email, first_name, last_name, role, id_number, program_or_dept, is_active, must_change_password, created_at " +
                           "FROM users WHERE role = @role AND (retired_at IS NOT NULL) = @retired";
            if (!string.IsNullOrWhiteSpace(searchKeyword))
            {
                query += " AND (first_name LIKE @search OR last_name LIKE @search OR CONCAT(first_name, ' ', last_name) LIKE @search OR ue_email LIKE @search OR id_number LIKE @search)";
            }

            using (MySqlCommand cmd = new MySqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@role", role);
                cmd.Parameters.AddWithValue("@retired", retired);
                if (!string.IsNullOrWhiteSpace(searchKeyword))
                {
                    cmd.Parameters.AddWithValue("@search", "%" + searchKeyword.Trim() + "%");
                }

                using (MySqlDataAdapter da = new MySqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }

        private void chkRetired_CheckedChanged(object sender, EventArgs e)
        {
            btnRetire.Enabled = btnUpdate.Enabled = !chkRetired.Checked;
            approveColumn.Visible = declineColumn.Visible = !chkRetired.Checked;
            dgvFaculty.DataSource = null;
            dgvStudents.DataSource = null;
            LoadUsers();
        }

        private void dgvFaculty_CellContentClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 ||
                (dgvFaculty.Columns[e.ColumnIndex].Name != "Approve" &&
                                   dgvFaculty.Columns[e.ColumnIndex].Name != "Decline"))
                return;

            DataGridViewRow row = dgvFaculty.Rows[e.RowIndex];
            if (!AdminValidation.TryGetUserId(row.Cells["user_id"].Value, out int userId) ||
                Convert.ToBoolean(row.Cells["is_active"].Value))
                return;

            bool approve = dgvFaculty.Columns[e.ColumnIndex].Name == "Approve";
            if (!approve &&
                MessageBox.Show(this,
                    $"Permanently delete the pending faculty registration for {Convert.ToString(row.Cells["ue_email"].Value)}?",
                    "Decline faculty registration", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            try
            {
                bool changed;
                using (MySqlConnection conn = Connection.GetConnection())
                {
                    if (approve)
                    {
                        using MySqlCommand cmd = new MySqlCommand(
                            "UPDATE users SET is_active = 1 WHERE user_id = @id AND role = 'Faculty' AND is_active = 0 AND retired_at IS NULL", conn);
                        cmd.Parameters.AddWithValue("@id", userId);
                        changed = cmd.ExecuteNonQuery() == 1;
                    }
                    else
                    {
                        changed = DeletePendingFacultyRegistration(conn, userId);
                    }
                }

                if (!changed)
                {
                    MessageBox.Show(this, "This registration is no longer pending. Refresh the list and try again.",
                        "Registration updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadUsers();
                    return;
                }

                MessageBox.Show(this,
                    approve ? "The faculty account has been approved and activated." : "The faculty registration was declined and deleted.",
                    approve ? "Faculty approved" : "Registration declined",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadDashboardStatistics();
                LoadUsers();
            }
            catch (MySqlException ex) when (ex.Number == 1451)
            {
                MessageBox.Show(this, "A record still links to this registration, so it could not be deleted.",
                    "Registration could not be declined", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (MySqlException)
            {
                MessageBox.Show(this, "We couldn't update this faculty registration. Check your connection and refresh the list.",
                    "Faculty registration unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static bool TryReadSearch(TextBox searchBox, out string searchKeyword)
        {
            try
            {
                searchKeyword = AdminValidation.Search(searchBox.Text);
                return true;
            }
            catch (ValidationException ex)
            {
                searchKeyword = "";
                MessageBox.Show(ex.Message, "Check the search text", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                searchBox.Focus();
                return false;
            }
        }

        private void btnSearch_Click(object sender, EventArgs e)
        {
            LoadUsers();
        }

        private void txtSearchName_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                btnSearch_Click(sender, e);
            }
        }

        private void txtSearchName_TextChanged(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtSearchName.Text))
            {
                LoadUsers();
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (!TryGetSelectedUser("permanently delete", out int userId))
                return;

            var row = GetSelectedUsersGrid().SelectedRows[0];
            string warning = $"Permanently delete {row.Cells["ue_email"].Value}, their consultation hours, and all their pending, upcoming, and past meeting records? This removes the meeting history for both participants and cannot be undone.";
            if (MessageBox.Show(this, warning, "Permanently delete account", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;
            try
            {
                using var conn = Connection.GetConnection();
                bool deleted = DeleteAccount(conn, userId);
                MessageBox.Show(this, deleted ? "The account and its schedule records were permanently deleted." : "The selected account is no longer available.",
                    "Delete account", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (MySqlException)
            {
                MessageBox.Show(this, "Deletion could not be confirmed. Refresh the user list before trying again.",
                    "Delete account", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            LoadUsers();
            LoadDashboardStatistics();
            LoadAppointments();
        }

        private static bool DeleteAccount(MySqlConnection conn, int userId)
        {
            using var transaction = conn.BeginTransaction();
            DesktopSchedule.Lock(conn, transaction);
            using var selected = new MySqlCommand("SELECT user_id FROM users WHERE user_id = @id AND role IN ('Student', 'Faculty') FOR UPDATE", conn, transaction);
            selected.Parameters.AddWithValue("@id", userId);
            if (selected.ExecuteScalar() == null) return false;

            using var meetings = new MySqlCommand("DELETE FROM appointments WHERE student_id = @id OR faculty_id = @id", conn, transaction);
            meetings.Parameters.AddWithValue("@id", userId);
            meetings.ExecuteNonQuery();
            using var hours = new MySqlCommand("DELETE FROM faculty_availability WHERE faculty_id = @id", conn, transaction);
            hours.Parameters.AddWithValue("@id", userId);
            hours.ExecuteNonQuery();
            using var account = new MySqlCommand("DELETE FROM users WHERE user_id = @id", conn, transaction);
            account.Parameters.AddWithValue("@id", userId);
            if (account.ExecuteNonQuery() != 1) return false;
            transaction.Commit();
            return true;
        }

        private void btnRetire_Click(object sender, EventArgs e)
        {
            if (!TryGetSelectedUser("retire", out int userId))
                return;

            DataGridView usersGrid = GetSelectedUsersGrid();
            string email = Convert.ToString(usersGrid.SelectedRows[0].Cells["ue_email"].Value) ?? "";
            string warning = $"Retire {email} and cancel their upcoming pending and approved meetings? The cancellations will appear in meeting requests. Past meetings will remain in the appointment history.";
            if (MessageBox.Show(this, warning, "Retire account", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            bool retired;
            try
            {
                using var conn = Connection.GetConnection();
                retired = RetireAccount(conn, userId);
            }
            catch (MySqlException)
            {
                MessageBox.Show(this, "We couldn't confirm the account retirement. Check your connection and refresh the list before trying again.",
                    "Retire account", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string message = retired ? "Account retired. Upcoming meetings were cancelled and history was retained." : "This account is already unavailable.";
            MessageBox.Show(this, message, "Retire account", MessageBoxButtons.OK, MessageBoxIcon.Information);
            if (signedInUser?.UserId == userId)
            {
                DialogResult = DialogResult.Retry;
                Close();
                return;
            }
            LoadUsers();
        }

        private static bool RetireAccount(MySqlConnection conn, int userId)
        {
            using var transaction = conn.BeginTransaction();
            DesktopSchedule.Lock(conn, transaction);
            using var lockAccount = new MySqlCommand("SELECT user_id FROM users WHERE user_id = @id AND retired_at IS NULL FOR UPDATE", conn, transaction);
            lockAccount.Parameters.AddWithValue("@id", userId);
            if (lockAccount.ExecuteScalar() == null)
                return false;

            using var appointments = new MySqlCommand("""
                UPDATE appointments SET status = 'Cancelled', faculty_remarks = 'Account retired by administrator.',
                    is_student_notified = 0, is_faculty_notified = 0
                WHERE (student_id = @id OR faculty_id = @id) AND status IN ('Pending','Approved') AND meeting_datetime > NOW()
                """, conn, transaction);
            appointments.Parameters.AddWithValue("@id", userId);
            appointments.ExecuteNonQuery();

            using var availability = new MySqlCommand("DELETE FROM faculty_availability WHERE faculty_id = @id", conn, transaction);
            availability.Parameters.AddWithValue("@id", userId);
            availability.ExecuteNonQuery();

            using var account = new MySqlCommand("UPDATE users SET is_active = 0, retired_at = NOW() WHERE user_id = @id", conn, transaction);
            account.Parameters.AddWithValue("@id", userId);
            account.ExecuteNonQuery();
            transaction.Commit();
            return true;
        }

        private static bool DeletePendingFacultyRegistration(MySqlConnection conn, int userId)
        {
            using var transaction = conn.BeginTransaction();
            using var lockAccount = new MySqlCommand(
                "SELECT user_id FROM users WHERE user_id = @id AND role = 'Faculty' AND is_active = 0 AND retired_at IS NULL FOR UPDATE",
                conn, transaction);
            lockAccount.Parameters.AddWithValue("@id", userId);
            if (lockAccount.ExecuteScalar() == null)
                return false;

            using var account = new MySqlCommand(
                "DELETE FROM users WHERE user_id = @id AND role = 'Faculty' AND is_active = 0 AND retired_at IS NULL", conn, transaction);
            account.Parameters.AddWithValue("@id", userId);
            if (account.ExecuteNonQuery() != 1)
                return false;

            transaction.Commit();
            return true;
        }

        private bool TryGetSelectedUser(string action, out int userId)
        {
            DataGridView usersGrid = GetSelectedUsersGrid();
            userId = 0;
            if (usersGrid.SelectedRows.Count == 1 && usersGrid.Columns.Contains("user_id") &&
                AdminValidation.TryGetUserId(usersGrid.SelectedRows[0].Cells["user_id"].Value, out userId))
                return true;

            MessageBox.Show($"Select the account you want to {action} in the user list.", "Choose an account", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            usersGrid.Focus();
            return false;
        }

        private DataGridView GetSelectedUsersGrid()
        {
            return tabUserRoleTabs.SelectedTab == tabStudents ? dgvStudents : dgvFaculty;
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            if (!TryGetSelectedUser("edit", out int userId))
                return;

            UserForm userForm = new UserForm(userId);
            DialogResult result = userForm.ShowDialog();
            if (result == DialogResult.OK)
            {
                LoadUsers();
            }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            UserForm userForm = new UserForm();
            DialogResult result = userForm.ShowDialog();
            if (result == DialogResult.OK)
            {
                LoadUsers();
            }
        }

        private void Dashboard_FormClosed(object? sender, FormClosedEventArgs e)
        {
            if (Owner is LoginForm loginForm)
                loginForm.DashboardClosed(this);
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Log out and return to the sign-in screen?", "Log out", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            DialogResult = DialogResult.Retry;
            Close();
        }

        private void label1_Click(object sender, EventArgs e)
        {

        }
    }
}
