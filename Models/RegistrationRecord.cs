namespace EventEaseApp.Models;

/// <summary>
/// A stored registration (one party booking one or more places for an event).
/// Immutable: check-in produces a new instance via <c>with</c>.
/// <see cref="Registration"/> remains the form model; this is what the service keeps.
/// </summary>
public sealed record RegistrationRecord
{
    public int Id { get; init; }
    public int EventId { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public int Attendees { get; init; }
    public DateTime RegisteredAt { get; init; }

    /// <summary>When the party was checked in at the event, or null if not (yet) attended.</summary>
    public DateTime? CheckedInAt { get; init; }

    public bool IsCheckedIn => CheckedInAt is not null;
}
