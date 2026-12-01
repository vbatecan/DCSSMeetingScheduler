namespace DCSSMeetingScheduler.Shared;

internal static class AdminValidation
{
    internal static readonly string[] Roles = Enum.GetNames<UserRole>();
    internal static readonly string[] AppointmentStatuses = ["All", "Pending", "Approved", "Declined", "Completed", "Cancelled"];

    internal static string AccountName(string value, string field) =>
        ValidationUtil.ValidateText(value, field, 50);

    internal static string AccountPassword(string value, bool editing) =>
        editing && value.Length == 0 ? "" : ValidationUtil.ValidatePassword(value, "Password", isNew: true);

    internal static string IdNumber(string value) =>
        ValidationUtil.ValidateText(value, "ID number", 20, required: false);

    internal static string ProgramOrDepartment(string value) =>
        ValidationUtil.ValidateText(value, "Program or department", 50, required: false);

    internal static string Search(string value) =>
        ValidationUtil.ValidateText(value, "Search text", 255, required: false);

    internal static bool TryGetUserId(object? value, out int userId) =>
        int.TryParse(value?.ToString(), out userId) && userId > 0;
}
