namespace EventEaseApp.Models;

/// <summary>
/// An event managed by EventEase. Immutable record: edits produce a new instance
/// via <c>with</c>, which keeps two-way binding predictable (parent owns the state).
/// </summary>
public sealed record EventItem
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public DateTime Date { get; init; }
    public string Location { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public EventCategory Category { get; init; }
    public int Capacity { get; init; }
}

public enum EventCategory
{
    Corporate,
    Social
}
