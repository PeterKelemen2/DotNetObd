using DotNetObd.Obd.Interfaces;

namespace DotNetObd.Obd.Models;


/// <summary>
/// Represents a schedule of PIDs to query with intervals in milliseconds.
/// </summary>
public class PidSchedule
{
    private readonly Dictionary<int, List<IObdPid>> _groups = new();

    public IReadOnlyDictionary<int, List<IObdPid>> Groups => _groups;

    public PidSchedule AddGroup(int intervalMs, params IObdPid[] pids)
    {
        if (intervalMs <= 0)
            throw new ArgumentException("Interval must be positive", nameof(intervalMs));
        
        if (!_groups.ContainsKey(intervalMs))
            _groups[intervalMs] = new List<IObdPid>();

        _groups[intervalMs].AddRange(pids);

        return this;
    }

    public IEnumerable<KeyValuePair<int, List<IObdPid>>> Enumerate() => _groups;
}