using System.Security.Cryptography;
using EventEaseApp.Models;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.JSInterop;

namespace EventEaseApp.Services;

/// <summary>
/// Per-user session state. Registered as <b>scoped</b>, which in Blazor Server means one instance
/// per circuit (browser tab), so users never see each other's data — unlike the singleton
/// <see cref="EventService"/>.
///
/// A circuit is lost on a page reload, so the state is also saved to the browser's sessionStorage
/// (encrypted and signed by ASP.NET Core Data Protection, so it can't be read or tampered with
/// client-side). It survives reloads and lasts until the tab is closed or <see cref="EndAsync"/>.
///
/// Browser storage needs JS interop, which isn't available during prerendering: call
/// <see cref="InitializeAsync"/> from <c>OnAfterRenderAsync</c> (done by SessionStatus in the layout).
/// </summary>
public sealed partial class UserSession(
    ProtectedSessionStorage storage, TimeProvider time, ILogger<UserSession> logger)
{
    private const string StorageKey = "eventease.session";

    private StoredSession _state = StoredSession.Create(time);
    private Task? _loading;

    /// <summary>Raised when the session is loaded or changes. Subscribers should re-render.</summary>
    public event Action? Changed;

    /// <summary>True once state has been restored from browser storage.</summary>
    public bool IsLoaded { get; private set; }

    public string SessionId => _state.SessionId;
    public DateTime StartedAt => _state.StartedAt;
    public string? FullName => _state.FullName;
    public string? Email => _state.Email;

    /// <summary>True once the user has given their details (by registering for an event).</summary>
    public bool IsIdentified => !string.IsNullOrEmpty(_state.Email);

    /// <summary>IDs of registrations made in this session.</summary>
    public IReadOnlyList<int> RegistrationIds => _state.RegistrationIds;

    /// <summary>Restores the session from browser storage. Safe to call more than once.</summary>
    public Task InitializeAsync() => _loading ??= LoadAsync();

    public async Task RecordRegistrationAsync(RegistrationRecord registration)
    {
        await InitializeAsync(); // never overwrite stored state we haven't read yet

        _state = _state with
        {
            FullName = registration.FullName,
            Email = registration.Email,
            RegistrationIds = _state.RegistrationIds.Contains(registration.Id)
                ? _state.RegistrationIds
                : [.. _state.RegistrationIds, registration.Id],
        };

        await SaveAsync();
        Changed?.Invoke();
    }

    /// <summary>Forgets the user and starts a fresh session.</summary>
    public async Task EndAsync()
    {
        _state = StoredSession.Create(time);
        try
        {
            await storage.DeleteAsync(StorageKey);
        }
        catch (Exception ex) when (IsStorageUnavailable(ex))
        {
            LogStorageError(logger, "clear", ex);
        }
        Changed?.Invoke();
    }

    private async Task LoadAsync()
    {
        try
        {
            var result = await storage.GetAsync<StoredSession>(StorageKey);
            if (result.Success && result.Value is { } saved) _state = saved;
            else await SaveAsync(); // persist the new session id so it survives a reload
        }
        catch (CryptographicException ex)
        {
            // Data Protection keys changed (e.g. app restarted without persisted keys): start over.
            LogUndecryptableSession(logger, ex);
            await SaveAsync();
        }
        catch (Exception ex) when (IsStorageUnavailable(ex))
        {
            LogStorageError(logger, "read", ex);
        }

        IsLoaded = true;
        Changed?.Invoke();
    }

    private async Task SaveAsync()
    {
        try
        {
            await storage.SetAsync(StorageKey, _state);
        }
        catch (Exception ex) when (IsStorageUnavailable(ex))
        {
            LogStorageError(logger, "write", ex);
        }
    }

    // JS interop fails when the browser has disconnected, or (InvalidOperationException) during prerendering.
    private static bool IsStorageUnavailable(Exception ex) =>
        ex is JSException or JSDisconnectedException or InvalidOperationException;

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not {Operation} session storage; session may not persist across reloads")]
    private static partial void LogStorageError(ILogger logger, string operation, Exception ex);

    [LoggerMessage(Level = LogLevel.Information, Message = "Stored session could not be decrypted; starting a new session")]
    private static partial void LogUndecryptableSession(ILogger logger, Exception ex);
}
