using MySqlConnector;

namespace DCSSMeetingScheduler.Shared;

internal static class DesktopSchedule
{
    // Cross-faculty bookings can compete for the same room.
    internal static void Lock(MySqlConnection connection, MySqlTransaction transaction)
    {
        using var command = new MySqlCommand("SELECT id FROM desktop_schedule_lock WHERE id = 1 FOR UPDATE", connection, transaction);
        if (command.ExecuteScalar() == null)
            throw new ValidationException("The scheduler database needs migration 002.");
    }

    internal static string? RoomForMeeting(MySqlConnection connection, MySqlTransaction transaction,
        int faculty, DateTime start, DateTime end)
    {
        using var command = new MySqlCommand("""
            SELECT CASE WHEN s.location IS NOT NULL OR LOWER(TRIM(f.location)) REGEXP '^online($|[ (])'
                THEN NULL ELSE NULLIF(TRIM(f.location), '') END
            FROM faculty_availability f LEFT JOIN shared_locations s
                ON s.location = CONVERT(TRIM(f.location) USING utf8mb4) COLLATE utf8mb4_unicode_ci
            WHERE f.faculty_id = @faculty AND f.days = @day AND f.start_time <= @start AND f.end_time >= @end
            ORDER BY f.availability_id LIMIT 1
            """, connection, transaction);
        command.Parameters.AddWithValue("@faculty", faculty);
        command.Parameters.AddWithValue("@day", start.DayOfWeek.ToString());
        command.Parameters.AddWithValue("@start", start.TimeOfDay);
        command.Parameters.AddWithValue("@end", end.TimeOfDay);
        object? result = command.ExecuteScalar();
        if (result == null)
            throw new ValidationException("The meeting is outside the current consultation hours. Choose another time.");
        return result == DBNull.Value ? null : (string)result;
    }

    internal static void ReserveForApproval(MySqlConnection conn, MySqlTransaction transaction, int faculty, int id)
    {
        using var read = new MySqlCommand("""
            SELECT student_id, meeting_datetime, COALESCE(meeting_end_datetime, meeting_datetime + INTERVAL 30 MINUTE)
            FROM appointments WHERE appointment_id = @id AND faculty_id = @faculty AND status = 'Pending' FOR UPDATE
            """, conn, transaction);
        read.Parameters.AddWithValue("@id", id);
        read.Parameters.AddWithValue("@faculty", faculty);
        int student;
        DateTime start, end;
        using (var reader = read.ExecuteReader())
        {
            if (!reader.Read()) throw new ValidationException("This request is no longer pending.");
            student = reader.GetInt32(0);
            start = reader.GetDateTime(1);
            end = reader.GetDateTime(2);
        }
        var room = RoomForMeeting(conn, transaction, faculty, start, end);
        if (BusyTimes(conn, transaction, student, faculty, room, start, end, id).Count > 0)
            throw new ValidationException("The student, faculty member, or room is now booked. Decline the request and ask the student to choose another time.");
        using var reserve = new MySqlCommand("UPDATE appointments SET reserved_room = @room WHERE appointment_id = @id", conn, transaction);
        reserve.Parameters.AddWithValue("@id", id);
        reserve.Parameters.AddWithValue("@room", (object?)room ?? DBNull.Value);
        reserve.ExecuteNonQuery();
    }

    internal static void CheckHoursChange(MySqlConnection conn, MySqlTransaction transaction, int faculty, int slot,
        string? day = null, TimeSpan start = default, TimeSpan end = default, string? location = null)
    {
        using var command = new MySqlCommand("""
            SELECT a.meeting_datetime, a.status, u.first_name, u.last_name FROM faculty_availability f
            JOIN appointments a ON a.faculty_id = f.faculty_id JOIN users u ON u.user_id = a.student_id
            WHERE f.availability_id = @slot AND f.faculty_id = @faculty
            AND f.days = ELT(WEEKDAY(a.meeting_datetime)+1,'Monday','Tuesday','Wednesday','Thursday','Friday','Saturday','Sunday')
            AND TIME(a.meeting_datetime) >= f.start_time
            AND TIME(COALESCE(a.meeting_end_datetime, a.meeting_datetime + INTERVAL 30 MINUTE)) <= f.end_time
            AND a.status IN ('Pending','Approved')
            AND COALESCE(a.meeting_end_datetime, a.meeting_datetime + INTERVAL 30 MINUTE) > NOW()
            AND (@day IS NULL OR f.days <> @day OR TRIM(COALESCE(f.location,'')) <> @location
                 OR TIME(a.meeting_datetime) < @start
                 OR TIME(COALESCE(a.meeting_end_datetime, a.meeting_datetime + INTERVAL 30 MINUTE)) > @end)
            ORDER BY a.meeting_datetime
            """, conn, transaction);
        command.Parameters.AddWithValue("@slot", slot);
        command.Parameters.AddWithValue("@faculty", faculty);
        command.Parameters.AddWithValue("@day", (object?)day ?? DBNull.Value);
        command.Parameters.AddWithValue("@location", location ?? "");
        command.Parameters.AddWithValue("@start", start);
        command.Parameters.AddWithValue("@end", end);
        using var reader = command.ExecuteReader();
        var affected = new List<string>();
        while (reader.Read()) affected.Add($"{reader.GetDateTime(0):ddd MMM d, h:mm tt} — {reader.GetString(2)} {reader.GetString(3)} ({reader.GetString(1)})");
        if (affected.Count > 0)
            throw new ValidationException("Resolve these meetings in Requests before changing their hours or location:\n" + string.Join("\n", affected));
    }

    internal static List<(DateTime Start, DateTime End)> BusyTimes(MySqlConnection connection,
        MySqlTransaction? transaction, int student, int faculty, string? room, DateTime start, DateTime end, int except = 0)
    {
        using var command = new MySqlCommand("""
            SELECT meeting_datetime, COALESCE(meeting_end_datetime, meeting_datetime + INTERVAL 30 MINUTE) AS ends
            FROM appointments WHERE appointment_id <> @except AND meeting_datetime < @end
            AND COALESCE(meeting_end_datetime, meeting_datetime + INTERVAL 30 MINUTE) > @start
            AND status IN ('Pending','Approved') AND (student_id = @student OR
                ((faculty_id = @faculty OR reserved_room = @room) AND
                 (status = 'Approved' OR meeting_end_datetime IS NULL OR
                  meeting_end_datetime <= DATE_ADD(meeting_datetime, INTERVAL @minutes MINUTE))))
            ORDER BY meeting_datetime
            """, connection, transaction);
        command.Parameters.AddWithValue("@except", except);
        command.Parameters.AddWithValue("@start", start);
        command.Parameters.AddWithValue("@end", end);
        command.Parameters.AddWithValue("@student", student);
        command.Parameters.AddWithValue("@faculty", faculty);
        command.Parameters.AddWithValue("@room", (object?)room ?? DBNull.Value);
        command.Parameters.AddWithValue("@minutes", StudentValidation.StandardMinutes);
        using var reader = command.ExecuteReader();
        var intervals = new List<(DateTime, DateTime)>();
        while (reader.Read()) intervals.Add((reader.GetDateTime(0), reader.GetDateTime(1)));
        return intervals;
    }
}
