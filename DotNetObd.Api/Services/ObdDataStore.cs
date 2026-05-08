using DotNetObd.Api.Models;
using DotNetObd.Obd.Models;

namespace DotNetObd.Api.Services;

/// <summary>
/// Thread-safe store for the latest OBD snapshot and connection state.
/// Written by the background service, read by HTTP endpoints.
/// </summary>
public class ObdDataStore
{
    private readonly ReaderWriterLockSlim _lock = new();

    private PidSnapshot? _snapshot;
    private ConnectionStatus _status = ConnectionStatus.Connecting;
    private DateTimeOffset? _lastConnectedAt;

    /// <summary>
    /// Fires whenever the snapshot or status changes. Subscribers should be cheap and non-blocking
    /// (the event is raised on the writer thread).
    /// </summary>
    public event Action? Changed;

    public void SetSnapshot(PidSnapshot snapshot)
    {
        _lock.EnterWriteLock();
        try { _snapshot = snapshot; }
        finally { _lock.ExitWriteLock(); }
        Changed?.Invoke();
    }

    public void SetStatus(ConnectionStatus status)
    {
        _lock.EnterWriteLock();
        try { _status = status; }
        finally { _lock.ExitWriteLock(); }
        Changed?.Invoke();
    }

    public void SetLastConnectedAt(DateTimeOffset at)
    {
        _lock.EnterWriteLock();
        try { _lastConnectedAt = at; }
        finally { _lock.ExitWriteLock(); }
    }

    public (ConnectionStatus Status, DateTimeOffset? LastConnectedAt, PidSnapshot? Snapshot) Read()
    {
        _lock.EnterReadLock();
        try { return (_status, _lastConnectedAt, _snapshot); }
        finally { _lock.ExitReadLock(); }
    }
}

