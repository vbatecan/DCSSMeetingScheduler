namespace DCSSMeetingScheduler.Shared;

internal static class StudentValidation
{
    internal static void ValidateStart(DateTime start, DateTime now)
    {
        if (start <= now)
            throw new ValidationException("Choose a meeting date and start time in the future.");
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
