using DotNetObd.Obd.Interfaces;

namespace DotNetObd.Obd.Models;

/// <summary>
/// Specifies the direction of value change that activates a <see cref="PidTrigger"/>.
/// </summary>
public enum DeltaDirection
{
    /// <summary>Fires on any change (increase or decrease) meeting the threshold magnitude.</summary>
    Any,
    /// <summary>Fires only when the value increases by at least the threshold.</summary>
    Increase,
    /// <summary>Fires only when the value decreases by at least the threshold.</summary>
    Decrease
}

/// <summary>
/// Defines a condition that temporarily promotes a set of PIDs to the fastest polling interval
/// when a watched PID's value changes beyond a configurable threshold.
/// </summary>
public class PidTrigger
{
    /// <summary>The PID whose value change is monitored each poll cycle.</summary>
    public IObdPid WatchedPid { get; }

    /// <summary>The magnitude of change required to fire the trigger.</summary>
    public double DeltaThreshold { get; }

    /// <summary>The direction of change that activates the trigger.</summary>
    public DeltaDirection Direction { get; }

    /// <summary>How long (ms) the affected PIDs stay promoted after the trigger fires.</summary>
    public int DurationMs { get; }

    /// <summary>
    /// The PIDs to promote when the trigger fires.
    /// <see cref="ICalculatedPid"/> entries are automatically expanded to their ECU dependencies.
    /// </summary>
    public IReadOnlyList<IObdPid> AffectedPids { get; }

    /// <param name="watchedPid">PID to watch.</param>
    /// <param name="deltaThreshold">Magnitude of change required.</param>
    /// <param name="direction">Which direction of change fires the trigger.</param>
    /// <param name="durationMs">How long promoted PIDs stay at the fast interval.</param>
    /// <param name="affectedPids">PIDs to promote when the trigger fires.</param>
    public PidTrigger(
        IObdPid watchedPid,
        double deltaThreshold,
        DeltaDirection direction,
        int durationMs,
        IReadOnlyList<IObdPid> affectedPids)
    {
        WatchedPid = watchedPid;
        DeltaThreshold = deltaThreshold;
        Direction = direction;
        DurationMs = durationMs;
        AffectedPids = affectedPids;
    }
}

