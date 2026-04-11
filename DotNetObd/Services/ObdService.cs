using System.Diagnostics;
using DotNetObd.Exceptions;
using DotNetObd.Obd.Interfaces;
using DotNetObd.Obd.Models;
using DotNetObd.Transport;

namespace DotNetObd.Services;

/// <summary>
/// High-level OBD-II service. Manages connection, PID caching, and the polling scheduler.
/// Create an instance via <see cref="CreateAsync"/>.
/// </summary>
public sealed class ObdService : IDisposable
{
    private readonly ObdClient _client;

    // Latest polled value per PID code
    private readonly Dictionary<string, double?> _latestValues = new();

    // Per-PID timestamp of the last successful poll (replaces the old group-keyed dictionary)
    private readonly Dictionary<string, long> _lastQueriedPid = new();

    // Trigger promotion: PID code → absolute expiry timestamp (stopwatch ms)
    private readonly Dictionary<string, long> _promotedUntilMs = new();

    // Snapshot of watched-PID values at the end of the previous poll cycle, used for delta calculation
    private readonly Dictionary<string, double?> _prevTriggerValues = new();

    private ObdService(ObdClient client)
    {
        _client = client;
    }

    /// <summary>
    /// Creates and connects a new <see cref="ObdService"/> instance.
    /// </summary>
    public static async Task<ObdService> CreateAsync(ITransport transport)
    {
        Console.WriteLine("Initializing OBD Service...");
        var client = new ObdClient(transport);
        await client.ConnectAsync();
        Console.WriteLine("OBD Service Initialized!");
        return new ObdService(client);
    }

    /// <summary>
    /// Query a PID, update the cache, and return its value.
    /// </summary>
    public async Task<double?> QueryAsync(IObdPid pid)
    {
        double? value;

        switch (pid)
        {
            case CalculatedPid<double> calcPid:
                value = calcPid.Decoder(_latestValues);
                break;

            case IEcuPid ecuPid:
                var raw = await _client.QueryPidAsync(ecuPid);
                value = raw == null ? null : Convert.ToDouble(raw);
                break;

            default:
                throw new InvalidOperationException($"Unsupported PID type: {pid.GetType().Name}");
        }

        if (value.HasValue)
            _latestValues[pid.Pid] = value;

        return value ?? (_latestValues.TryGetValue(pid.Pid, out var cached) ? cached : null);
    }

    /// <summary>
    /// Get the last known value of a PID (without querying ECU).
    /// </summary>
    public double? GetLastValue(string pid) => _latestValues.TryGetValue(pid, out var val) ? val : null;

    /// <summary>
    /// Polls the schedule once, respecting per-PID intervals and active trigger promotions.
    /// </summary>
    public async Task<PidSnapshot> PollSchedulerAsync(
        PidSchedule schedule,
        Stopwatch stopwatch,
        bool forceQueryAll = false)
    {
        if (stopwatch == null) throw new ArgumentNullException(nameof(stopwatch));

        var now = stopwatch.ElapsedMilliseconds;
        var fastestInterval = schedule.Groups.Keys.Min();

        var snapshot = new PidSnapshot
        {
            TimestampMs = now,
            Values = new Dictionary<string, (string Name, double? Value)>()
        };

        // Prefill snapshot with cached values
        foreach (var group in schedule.Groups)
            foreach (var pid in group.Value)
                snapshot.Values[pid.Pid] = (pid.Name, GetLastValue(pid.Pid));

        // Poll each PID independently based on its effective interval
        foreach (var group in schedule.Groups)
        {
            int interval = group.Key;

            foreach (var pid in group.Value)
            {
                int effectiveInterval = IsPromoted(pid.Pid, now) ? fastestInterval : interval;

                bool shouldPoll = forceQueryAll
                    || !_lastQueriedPid.TryGetValue(pid.Pid, out var lastQueried)
                    || now - lastQueried >= effectiveInterval;

                if (!shouldPoll) continue;

                try
                {
                    var value = await QueryAsync(pid);
                    snapshot.Values[pid.Pid] = (pid.Name, value);
                    _lastQueriedPid[pid.Pid] = now;
                }
                catch (PidException) { /* keep prefilled cached value */ }
                catch (TransportException) { /* keep prefilled cached value */ }
            }
        }

        var triggerNow = stopwatch.ElapsedMilliseconds;

        // Evaluate triggers after polling so deltas compare previous cycle vs freshly queried values.
        EvaluateTriggers(schedule, triggerNow);

        // Snapshot current values of all watched PIDs for the next cycle's delta calculation.
        foreach (var trigger in schedule.Triggers)
        {
            var code = trigger.WatchedPid.Pid;
            if (_latestValues.TryGetValue(code, out var val))
                _prevTriggerValues[code] = val;
        }

        return snapshot;
    }

    // ── Trigger evaluation ────────────────────────────────────────────────────

    private bool IsPromoted(string pidCode, long now)
        => _promotedUntilMs.TryGetValue(pidCode, out var until) && until > now;

    private void EvaluateTriggers(PidSchedule schedule, long now)
    {
        if (schedule.Triggers.Count == 0) return;

        // Build a flat index of all schedule PIDs once per call for cascade resolution
        var pidIndex = schedule.Groups.Values
            .SelectMany(g => g)
            .ToDictionary(p => p.Pid);

        foreach (var trigger in schedule.Triggers)
        {
            var watchCode = trigger.WatchedPid.Pid;

            if (!_latestValues.TryGetValue(watchCode, out var current) || current == null) continue;
            if (!_prevTriggerValues.TryGetValue(watchCode, out var previous) || previous == null) continue;

            var delta = current.Value - previous.Value;

            bool fires = trigger.Direction switch
            {
                DeltaDirection.Any => Math.Abs(delta) >= trigger.DeltaThreshold,
                DeltaDirection.Increase => delta >= trigger.DeltaThreshold,
                DeltaDirection.Decrease => delta <= -trigger.DeltaThreshold,
                _ => false
            };

            if (!fires) continue;

            var visited = new HashSet<string>();
            foreach (var affected in trigger.AffectedPids)
            {
                foreach (var ecuPid in ResolveCascade(affected, pidIndex, visited))
                {
                    var expiry = now + trigger.DurationMs;
                    _promotedUntilMs.TryGetValue(ecuPid.Pid, out var existing);
                    var shouldUpdate = expiry > existing;
                    if (shouldUpdate)
                        _promotedUntilMs[ecuPid.Pid] = expiry;

                    if (shouldUpdate)
                    {
                        Console.WriteLine(
                            "[Scheduler] Promotion: watched {0} ({1:0.###}->{2:0.###}, d={3:0.###}) -> {4} for {5}ms (until {6}ms)",
                            trigger.WatchedPid.Name,
                            previous.Value,
                            current.Value,
                            delta,
                            ecuPid.Name,
                            trigger.DurationMs,
                            expiry);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Recursively resolves an affected PID to the ECU PIDs that actually need promoting.
    /// IEcuPids are returned directly; ICalculatedPids are expanded via their DependencyPids.
    /// </summary>
    private static IEnumerable<IObdPid> ResolveCascade(
        IObdPid pid,
        Dictionary<string, IObdPid> pidIndex,
        HashSet<string> visited)
    {
        if (!visited.Add(pid.Pid))
            yield break; // cycle guard

        if (pid is IEcuPid)
        {
            yield return pid;
        }
        else if (pid is ICalculatedPid calcPid)
        {
            foreach (var depCode in calcPid.DependencyPids)
            {
                if (!pidIndex.TryGetValue(depCode, out var depPid)) continue;
                foreach (var resolved in ResolveCascade(depPid, pidIndex, visited))
                    yield return resolved;
            }
        }
    }

    /// <inheritdoc/>
    public void Dispose() => _client.Dispose();
}

