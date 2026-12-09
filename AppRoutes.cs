namespace EventEaseApp;

/// <summary>
/// Single source of truth for URLs used in links and NavigateTo calls,
/// so a route change only needs updating here and in the page's @page directive.
/// Relative paths (no leading slash) resolve against &lt;base href="/"&gt;,
/// which keeps the app working if hosted under a sub-path.
/// </summary>
public static class AppRoutes
{
    public const string Home = "";
    public const string Events = "events";
    public const string Register = "register";
    public const string Attendance = "attendance";
    public const string MyRegistrations = "my-registrations";

    public static string EventDetails(int id) => $"events/{id}";
    public static string RegisterForEvent(int id) => $"events/{id}/register";
    public static string AttendanceForEvent(int id) => $"attendance/{id}";
}
