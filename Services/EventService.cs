using System.Diagnostics.CodeAnalysis;
using EventEaseApp.Models;

namespace EventEaseApp.Services;

/// <summary>
/// In-memory mock data store. Registered as a singleton, so all users share the data
/// until the app restarts. Swap for an API/database-backed implementation later.
/// </summary>
public sealed class EventService(TimeProvider time)
{
    private readonly Lock _lock = new();
    private readonly List<EventItem> _events =
    [
        new() { Id = 1, Name = "Annual Leadership Summit", Date = new DateTime(2027, 1, 21, 9, 0, 0),
                Location = "Grand Hyatt, Copenhagen", Category = EventCategory.Corporate, Capacity = 250,
                Description = "A full-day summit for senior leaders featuring keynotes and strategy workshops." },
        new() { Id = 2, Name = "Product Launch Gala", Date = new DateTime(2027, 2, 12, 18, 30, 0),
                Location = "Tivoli Congress Center, Copenhagen", Category = EventCategory.Corporate, Capacity = 400,
                Description = "Evening launch event with live demos, dinner and networking." },
        new() { Id = 3, Name = "Spring Wedding Showcase", Date = new DateTime(2027, 3, 20, 11, 0, 0),
                Location = "Marselisborg Park, Aarhus", Category = EventCategory.Social, Capacity = 150,
                Description = "Meet our planners, florists and caterers for your perfect day." },
        new() { Id = 4, Name = "Team Building Retreat", Date = new DateTime(2027, 4, 8, 8, 0, 0),
                Location = "Skagen Strand Hotel, Skagen", Category = EventCategory.Corporate, Capacity = 60,
                Description = "Two days of outdoor activities and facilitated team sessions." },
        new() { Id = 5, Name = "Summer Charity Garden Party", Date = new DateTime(2027, 6, 19, 15, 0, 0),
                Location = "Frederiksberg Gardens, Copenhagen", Category = EventCategory.Social, Capacity = 300,
                Description = "An afternoon of music, food and fundraising for local causes." },
    ];

    // Sample data so the attendance tracker has something to show on first run.
    private readonly List<RegistrationRecord> _registrations =
    [
        new() { Id = 1, EventId = 1, FullName = "Anna Jensen", Email = "anna@example.com", Attendees = 1,
                RegisteredAt = new DateTime(2026, 11, 2, 10, 15, 0) },
        new() { Id = 2, EventId = 1, FullName = "Lars Nielsen", Email = "lars@example.com", Attendees = 3,
                RegisteredAt = new DateTime(2026, 11, 5, 14, 40, 0) },
        new() { Id = 3, EventId = 2, FullName = "Maja Hansen", Email = "maja@example.com", Attendees = 2,
                RegisteredAt = new DateTime(2026, 11, 20, 9, 5, 0) },
        new() { Id = 4, EventId = 4, FullName = "Peter Larsen", Email = "peter@example.com", Attendees = 4,
                RegisteredAt = new DateTime(2026, 12, 1, 16, 30, 0) },
    ];
    private int _nextRegistrationId = 5;

    /// <summary>
    /// Raised after any change to events or registrations. Because this service is shared by every
    /// user, pages subscribe so that one user's change (e.g. a check-in) appears live for everyone.
    /// Handlers run on the caller's thread: use <c>InvokeAsync(StateHasChanged)</c> in components.
    /// </summary>
    public event Action? Changed;

    public IReadOnlyList<EventItem> GetEvents()
    {
        lock (_lock) return _events.OrderBy(e => e.Date).ToList();
    }

    public EventItem? GetEvent(int id)
    {
        lock (_lock) return _events.FirstOrDefault(e => e.Id == id);
    }

    public void UpdateEvent(EventItem updated)
    {
        lock (_lock)
        {
            var index = _events.FindIndex(e => e.Id == updated.Id);
            if (index < 0) return;
            _events[index] = updated;
        }
        Changed?.Invoke();
    }

    /// <summary>
    /// Stores a registration if the event exists and has room for the requested places.
    /// The capacity check and insert happen under one lock, so concurrent users can't overbook.
    /// </summary>
    public bool TryRegister(Registration form, [NotNullWhen(true)] out RegistrationRecord? record)
    {
        record = null;
        lock (_lock)
        {
            var ev = _events.FirstOrDefault(e => e.Id == form.EventId);
            if (ev is null || RegisteredPlaces(form.EventId) + form.Attendees > ev.Capacity) return false;

            record = new RegistrationRecord
            {
                Id = _nextRegistrationId++,
                EventId = form.EventId,
                FullName = form.FullName.Trim(),
                Email = form.Email.Trim(),
                Attendees = form.Attendees,
                RegisteredAt = Now,
            };
            _registrations.Add(record);
        }
        Changed?.Invoke();
        return true;
    }

    public int GetRegisteredCount(int eventId)
    {
        lock (_lock) return RegisteredPlaces(eventId);
    }

    public int GetRemainingCapacity(int eventId)
    {
        lock (_lock)
        {
            var ev = _events.FirstOrDefault(e => e.Id == eventId);
            return ev is null ? 0 : Math.Max(0, ev.Capacity - RegisteredPlaces(eventId));
        }
    }

    public IReadOnlyList<RegistrationRecord> GetRegistrations(int eventId)
    {
        lock (_lock) return _registrations.Where(r => r.EventId == eventId).OrderBy(r => r.FullName).ToList();
    }

    public IReadOnlyList<RegistrationRecord> GetRegistrations(IEnumerable<int> registrationIds)
    {
        var ids = registrationIds.ToHashSet();
        lock (_lock) return _registrations.Where(r => ids.Contains(r.Id)).OrderBy(r => r.RegisteredAt).ToList();
    }

    /// <summary>Marks a registration's party as attended (or undoes it). Returns false if not found.</summary>
    public bool SetCheckedIn(int registrationId, bool checkedIn)
    {
        lock (_lock)
        {
            var index = _registrations.FindIndex(r => r.Id == registrationId);
            if (index < 0) return false;
            if (_registrations[index].IsCheckedIn == checkedIn) return true;
            _registrations[index] = _registrations[index] with { CheckedInAt = checkedIn ? Now : null };
        }
        Changed?.Invoke();
        return true;
    }

    public AttendanceSummary? GetAttendanceSummary(int eventId)
    {
        lock (_lock)
        {
            var ev = _events.FirstOrDefault(e => e.Id == eventId);
            return ev is null ? null : Summarize(ev);
        }
    }

    public IReadOnlyList<AttendanceSummary> GetAttendanceSummaries()
    {
        lock (_lock) return _events.OrderBy(e => e.Date).Select(Summarize).ToList();
    }

    private DateTime Now => time.GetLocalNow().DateTime;

    // Callers must hold _lock.
    private int RegisteredPlaces(int eventId) =>
        _registrations.Where(r => r.EventId == eventId).Sum(r => r.Attendees);

    private AttendanceSummary Summarize(EventItem ev)
    {
        var regs = _registrations.Where(r => r.EventId == ev.Id).ToList();
        return new AttendanceSummary(
            ev,
            RegisteredPlaces: regs.Sum(r => r.Attendees),
            CheckedInPlaces: regs.Where(r => r.IsCheckedIn).Sum(r => r.Attendees),
            Parties: regs.Count,
            CheckedInParties: regs.Count(r => r.IsCheckedIn));
    }
}
