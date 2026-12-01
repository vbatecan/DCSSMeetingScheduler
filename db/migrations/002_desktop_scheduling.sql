-- MariaDB. Apply after migration 001; safe to resume after an interrupted run.
-- Run with the scheduler database selected.
ALTER TABLE users ADD COLUMN IF NOT EXISTS retired_at DATETIME NULL;
ALTER TABLE appointments ADD COLUMN IF NOT EXISTS reserved_room VARCHAR(100) NULL,
    ADD INDEX IF NOT EXISTS ix_room_time (reserved_room, meeting_datetime);
CREATE TABLE IF NOT EXISTS desktop_schedule_lock (id INT PRIMARY KEY);
INSERT IGNORE INTO desktop_schedule_lock VALUES (1);
CREATE TABLE IF NOT EXISTS shared_locations (location VARCHAR(100) PRIMARY KEY);
INSERT IGNORE INTO shared_locations VALUES ('DCSS Faculty Room');

-- Preserve the room for existing bookings where the published hours identify it.
UPDATE appointments a JOIN faculty_availability f ON f.faculty_id = a.faculty_id
    AND f.days = ELT(WEEKDAY(a.meeting_datetime)+1,'Monday','Tuesday','Wednesday','Thursday','Friday','Saturday','Sunday')
    AND f.start_time <= TIME(a.meeting_datetime)
    AND f.end_time >= TIME(COALESCE(a.meeting_end_datetime, a.meeting_datetime + INTERVAL 30 MINUTE))
LEFT JOIN shared_locations s ON s.location = CONVERT(TRIM(f.location) USING utf8mb4) COLLATE utf8mb4_unicode_ci
SET a.reserved_room = TRIM(f.location), a.updated_at = a.updated_at
WHERE a.reserved_room IS NULL AND s.location IS NULL AND TRIM(f.location) <> ''
    AND LOWER(TRIM(f.location)) NOT REGEXP '^online($|[ (])';
