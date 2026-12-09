using Microsoft.AspNetCore.Components.Server.Circuits;

namespace EventEaseApp.Services;

/// <summary>
/// App-wide count of connected user sessions (Blazor circuits). Singleton; fed by
/// <see cref="SessionTrackingCircuitHandler"/>.
/// </summary>
public sealed class SessionTracker
{
    private int _active;

    public int ActiveSessions => Volatile.Read(ref _active);

    /// <summary>Raised when a session connects or disconnects. Handlers run on a background thread.</summary>
    public event Action? Changed;

    internal void Opened()
    {
        Interlocked.Increment(ref _active);
        Changed?.Invoke();
    }

    internal void Closed()
    {
        Interlocked.Decrement(ref _active);
        Changed?.Invoke();
    }
}

/// <summary>Scoped per circuit: reports circuit open/close to the <see cref="SessionTracker"/>.</summary>
public sealed class SessionTrackingCircuitHandler(SessionTracker tracker) : CircuitHandler
{
    public override Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        tracker.Opened();
        return Task.CompletedTask;
    }

    public override Task OnCircuitClosedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        tracker.Closed();
        return Task.CompletedTask;
    }
}
