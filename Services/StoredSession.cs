namespace EventEaseApp.Services;

/// <summary>
/// The part of <see cref="UserSession"/> saved to browser storage. Immutable, like the app's other
/// state: changes produce a new instance via <c>with</c>.
/// </summary>
internal sealed record StoredSession(
    string SessionId,
    DateTime StartedAt,
    string? FullName,
    string? Email,
    IReadOnlyList<int> RegistrationIds)
{
    public static StoredSession Create(TimeProvider time) =>
        new(Guid.NewGuid().ToString("N"), time.GetLocalNow().DateTime, null, null, []);
}
