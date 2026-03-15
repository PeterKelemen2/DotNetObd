using DotNetObd.Obd.Interfaces;

namespace DotNetObd.Obd.Models;

/// <summary>
/// Represents a schedule of PIDs to query with intervals in milliseconds,
/// plus optional triggers that temporarily promote individual PIDs to the fastest interval.
/// </summary>
public class PidSchedule
{
    private readonly Dictionary<int, List<IObdPid>> _groups = new();
    private readonly List<PidTrigger> _triggers = new();

    /// <summary>All poll groups, keyed by interval in milliseconds.</summary>
    public IReadOnlyDictionary<int, List<IObdPid>> Groups => _groups;

    /// <summary>All registered triggers.</summary>
    public IReadOnlyList<PidTrigger> Triggers => _triggers;

    /// <summary>
    /// Lazily computed validation warnings. Checks for missing <see cref="ICalculatedPid"/>
    /// dependencies and PIDs targeted by more than one trigger.
    /// </summary>
    public IReadOnlyList<string> Warnings
    {
        get
        {
            var warnings = new List<string>();
            var allPidCodes = _groups.Values.SelectMany(g => g).Select(p => p.Pid).ToHashSet();

            // Missing CalculatedPid dependencies
            foreach (var pid in _groups.Values.SelectMany(g => g))
            {
                if (pid is ICalculatedPid calcPid)
                {
                    foreach (var dep in calcPid.DependencyPids)
                    {
                        if (!allPidCodes.Contains(dep))
                            warnings.Add($"'{pid.Name}' depends on PID '{dep}' which is not present in any group.");
                    }
                }
            }

            // Stacked triggers (same affected PID in multiple triggers)
            var hitCount = new Dictionary<string, int>();
            foreach (var trigger in _triggers)
                foreach (var affected in trigger.AffectedPids)
                    hitCount[affected.Pid] = hitCount.GetValueOrDefault(affected.Pid) + 1;

            foreach (var (pidCode, count) in hitCount)
            {
                if (count > 1)
                {
                    var name = _groups.Values.SelectMany(g => g)
                        .FirstOrDefault(p => p.Pid == pidCode)?.Name ?? pidCode;
                    warnings.Add(
                        $"'{name}' is targeted by {count} triggers; all will independently extend its promotion window.");
                }
            }

            return warnings;
        }
    }

    /// <summary>
    /// Adds a group of PIDs that should be polled at the given interval.
    /// </summary>
    /// <param name="intervalMs">Poll interval in milliseconds. Must be positive.</param>
    /// <param name="pids">One or more PIDs to include in this group.</param>
    public PidSchedule AddGroup(int intervalMs, params IObdPid[] pids)
    {
        if (intervalMs <= 0)
            throw new ArgumentException("Interval must be positive", nameof(intervalMs));

        if (!_groups.ContainsKey(intervalMs))
            _groups[intervalMs] = new List<IObdPid>();

        _groups[intervalMs].AddRange(pids);

        return this;
    }

    /// <summary>
    /// Adds a trigger that promotes <paramref name="affectedPids"/> to the fastest poll interval
    /// for <paramref name="durationMs"/> milliseconds whenever <paramref name="watchedPid"/> changes
    /// by more than <paramref name="deltaThreshold"/> in either direction.
    /// </summary>
    /// <param name="watchedPid">The PID whose value change is monitored.</param>
    /// <param name="deltaThreshold">Minimum magnitude of change to fire the trigger.</param>
    /// <param name="durationMs">How long affected PIDs stay at the fast interval after firing.</param>
    /// <param name="affectedPids">PIDs to promote. <see cref="ICalculatedPid"/>s are expanded to their ECU dependencies.</param>
    public PidSchedule AddTrigger(IObdPid watchedPid, double deltaThreshold, int durationMs, params IObdPid[] affectedPids)
        => AddTrigger(watchedPid, deltaThreshold, DeltaDirection.Any, durationMs, affectedPids);

    /// <summary>
    /// Adds a directional trigger that promotes <paramref name="affectedPids"/> when
    /// <paramref name="watchedPid"/> changes in the specified <paramref name="direction"/>
    /// by more than <paramref name="deltaThreshold"/>.
    /// </summary>
    /// <param name="watchedPid">The PID whose value change is monitored.</param>
    /// <param name="deltaThreshold">Minimum magnitude of change to fire the trigger.</param>
    /// <param name="direction">Only <see cref="DeltaDirection.Increase"/>, <see cref="DeltaDirection.Decrease"/>, or <see cref="DeltaDirection.Any"/>.</param>
    /// <param name="durationMs">How long affected PIDs stay at the fast interval after firing.</param>
    /// <param name="affectedPids">PIDs to promote. <see cref="ICalculatedPid"/>s are expanded to their ECU dependencies.</param>
    public PidSchedule AddTrigger(IObdPid watchedPid, double deltaThreshold, DeltaDirection direction, int durationMs, params IObdPid[] affectedPids)
    {
        if (deltaThreshold <= 0)
            throw new ArgumentException("Delta threshold must be positive.", nameof(deltaThreshold));
        if (durationMs <= 0)
            throw new ArgumentException("Duration must be positive.", nameof(durationMs));

        _triggers.Add(new PidTrigger(watchedPid, deltaThreshold, direction, durationMs, affectedPids));
        return this;
    }

    /// <inheritdoc/>
    public override string ToString()
    {
        var lines = new List<string> { "PidSchedule:" };

        foreach (var g in _groups)
            lines.Add($"  [{g.Key}ms] {string.Join(", ", g.Value.Select(p => p.Name))}");

        if (_triggers.Count > 0)
        {
            lines.Add("Triggers:");
            foreach (var t in _triggers)
            {
                var dir = t.Direction == DeltaDirection.Any ? "±" :
                          t.Direction == DeltaDirection.Increase ? "+" : "-";
                var affected = string.Join(", ", t.AffectedPids.Select(p => p.Name));
                lines.Add($"  {t.WatchedPid.Name} {dir}{t.DeltaThreshold} → [{affected}] for {t.DurationMs}ms");
            }
        }

        var warnings = Warnings;
        if (warnings.Count > 0)
        {
            lines.Add("Warnings:");
            foreach (var w in warnings)
                lines.Add($"  ⚠ {w}");
        }

        return string.Join("\n", lines);
    }
}