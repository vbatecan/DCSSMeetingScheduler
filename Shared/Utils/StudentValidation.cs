namespace DCSSMeetingScheduler.Shared;

internal static class StudentValidation
{
    internal const int BookingWindowDays = 30;
    internal const int StandardMinutes = 30;
    internal const int StartOffsetMinutes = 1;

    internal static double FirstBookableMinute(TimeSpan openingTime)
    {
        // The time picker accepts whole minutes, including for older schedules saved with seconds.
        return Math.Ceiling(openingTime.TotalMinutes) + StartOffsetMinutes;
    }

    internal static (DateTime Start, DateTime End)? SuggestTime(DayOfWeek day, TimeSpan opening,
        TimeSpan closing, DateTime now, IEnumerable<(DateTime Start, DateTime End)> busy)
    {
        int daysAhead = ((int)day - (int)now.DayOfWeek + 7) % 7;
        for (DateTime date = now.Date.AddDays(daysAhead); date <= now.Date.AddDays(BookingWindowDays); date = date.AddDays(7))
        {
            DateTime start = date.AddMinutes(FirstBookableMinute(opening));
            if (start <= now) start = now.Date.AddMinutes(Math.Floor(now.TimeOfDay.TotalMinutes) + 1);
            DateTime limit = date.AddMinutes(Math.Floor(closing.TotalMinutes));
            foreach (var block in busy)
            {
                if (block.End <= start) continue;
                if (block.Start >= limit) break;
                var gapEnd = block.Start.Date.AddMinutes(Math.Floor(block.Start.TimeOfDay.TotalMinutes));
                if (gapEnd > start) return (start, start.AddMinutes(Math.Min(StandardMinutes, (gapEnd - start).TotalMinutes)));
                start = block.End.Date.AddMinutes(Math.Ceiling(block.End.TimeOfDay.TotalMinutes));
            }
            if (start < limit) return (start, start.AddMinutes(Math.Min(StandardMinutes, (limit - start).TotalMinutes)));
        }
        return null;
    }

    internal static void ValidateStart(DateTime start, DateTime now)
    {
        if (start <= now)
            throw new ValidationException("Choose a meeting date and start time in the future.");
        if (start.Date > now.Date.AddDays(BookingWindowDays))
            throw new ValidationException($"Choose a meeting date within the next {BookingWindowDays} days.");
    }

    internal static void ValidateEnd(DateTime start, DateTime end)
    {
        if (end.Date != start.Date || end <= start)
            throw new ValidationException("Choose an end time after the start time on the same day.");
    }

    internal static int ValidateYear(int selectedIndex, int count)
    {
        if (selectedIndex < 0 || selectedIndex >= count)
            throw new ValidationException("Choose your year level from the list.");
        return selectedIndex;
    }

    internal static string ValidateSection(string section) =>
        ValidationUtil.ValidateText(section, "Section", 50, required: false);

    internal static void ValidateCancellation(string? status)
    {
        if (status is "Pending" or "Approved") return;
        throw new ValidationException(status switch
        {
            "Cancelled" => "This request has already been cancelled.",
            "Completed" => "This meeting is complete. Only upcoming requests can be cancelled.",
            "Declined" => "The faculty member has already declined this request.",
            _ => "Refresh your meeting requests, then select a pending or approved request."
        });
    }
}
