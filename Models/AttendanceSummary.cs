namespace EventEaseApp.Models;

/// <summary>Participation figures for one event. Places = individual attendees; parties = registrations.</summary>
public sealed record AttendanceSummary(
    EventItem Event,
    int RegisteredPlaces,
    int CheckedInPlaces,
    int Parties,
    int CheckedInParties)
{
    public int RemainingPlaces => Math.Max(0, Event.Capacity - RegisteredPlaces);

    /// <summary>Share of registered places that have checked in (0–100).</summary>
    public double AttendanceRate => RegisteredPlaces == 0 ? 0 : 100.0 * CheckedInPlaces / RegisteredPlaces;

    /// <summary>Share of capacity that is booked (0–100).</summary>
    public double FillRate => Event.Capacity == 0 ? 0 : 100.0 * RegisteredPlaces / Event.Capacity;
}
