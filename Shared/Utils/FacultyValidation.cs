namespace DCSSMeetingScheduler.Shared;

internal static class FacultyValidation
{
    internal static readonly string[] Days =
        ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"];
    internal static readonly string[] StatusFilters =
        ["All", "Pending", "Approved", "Declined", "Completed", "Cancelled"];

    internal static (string Day, string Location) ValidateHours(
        string? day, TimeSpan start, TimeSpan end, string? location)
    {
        string selectedDay = ValidationUtil.ValidateChoice(day, "day of the week", Days);
        if (end <= start)
            throw new ValidationException("Choose an end time later than the start time on the same day.");

        return (selectedDay, ValidationUtil.ValidateText(location, "Location", 100, required: false));
    }

    internal static void ValidateRequestAction(string? currentStatus, string newStatus)
    {
        string requiredStatus = newStatus is "Completed" or "Cancelled" ? "Approved" : "Pending";
        if (currentStatus != requiredStatus)
            throw new ValidationException($"Choose a {requiredStatus.ToLowerInvariant()} request to mark it as {newStatus.ToLowerInvariant()}.");
    }
}
