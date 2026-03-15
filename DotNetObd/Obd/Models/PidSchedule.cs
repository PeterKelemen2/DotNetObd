using DotNetObd.Obd.Interfaces;

namespace DotNetObd.Obd.Models;


/// <summary>
/// Represents a schedule of PIDs to query with intervals in milliseconds.
/// </summary>
public class PidSchedule
{
    private readonly Dictionary<int, List<IObdPid>> _groups = new();

    /// <summary>All poll groups, keyed by interval in milliseconds.</summary>
    public IReadOnlyDictionary<int, List<IObdPid>> Groups => _groups;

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

    /// <inheritdoc/>
    public override string ToString()
    {
        var lines = _groups.Select(g =>
            $"  [{g.Key}ms] {string.Join(", ", g.Value.Select(p => p.Name))}");
        return "PidSchedule:\n" + string.Join("\n", lines);
    }
}