using System.Diagnostics;
using DotNetObd.Api.Configuration;
using DotNetObd.Api.Models;
using DotNetObd.Obd.Interfaces;
using DotNetObd.Obd.Models;
using Microsoft.Extensions.Options;

namespace DotNetObd.Api.Services;

/// <summary>
/// Drives <see cref="ObdDataStore"/> with synthetic values when test mode is active.
/// Uses the active <see cref="PidSchedule"/> for timing (each group's IntervalMs is
/// respected) and per-PID phase configs (up -> flat -> down cycling) from
/// <see cref="SimulationStore"/>.
/// </summary>
public class SimulatorBackgroundService : BackgroundService
{
    private readonly SimulationStore _simulationStore;
    private readonly ScheduleStore _scheduleStore;
    private readonly ObdDataStore _dataStore;
    private readonly ILogger<SimulatorBackgroundService> _logger;
    private readonly SimulationOptions _options;

    private volatile PidSchedule _activeSchedule = new();
    private CancellationTokenSource _restartCts = new();

    public SimulatorBackgroundService(
        SimulationStore simulationStore,
        ScheduleStore scheduleStore,
        ObdDataStore dataStore,
        ILogger<SimulatorBackgroundService> logger,
        IOptions<SimulationOptions> options)
    {
        _simulationStore = simulationStore;
        _scheduleStore = scheduleStore;
        _dataStore = dataStore;
        _logger = logger;
        _options = options.Value;

        _scheduleStore.Changed += OnRestart;
        _simulationStore.Changed += OnRestart;
    }

    private void OnRestart()
    {
        var old = Interlocked.Exchange(ref _restartCts, new CancellationTokenSource());
        old.Cancel();
        old.Dispose();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            // Idle until test mode is switched on.
            if (!_simulationStore.IsTestModeEnabled)
            {
                using var idleCts = CancellationTokenSource.CreateLinkedTokenSource(
                    stoppingToken, _restartCts.Token);
                try { await Task.Delay(Timeout.Infinite, idleCts.Token); }
                catch (OperationCanceledException) { }
                continue;
            }

            _activeSchedule = _scheduleStore.BuildPidSchedule();
            _dataStore.SetStatus(ConnectionStatus.Simulating);
            _logger.LogInformation("Simulator started.");

            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(
                stoppingToken, _restartCts.Token);
            var sessionToken = linkedCts.Token;

            var simConfig = _simulationStore.Current;
            var rng = new Random();
            var pidStates = new Dictionary<string, PidSimState>(StringComparer.OrdinalIgnoreCase);
            var lastQueriedPidMs = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            var promotedUntilMs = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            var prevTriggerValues = new Dictionary<string, double?>(StringComparer.OrdinalIgnoreCase);

            foreach (var (_, pids) in _activeSchedule.Groups)
            {
                foreach (var pid in pids)
                {
                    if (pidStates.ContainsKey(pid.Pid)) continue;
                    var cfg = GetPidConfig(pid.Pid, simConfig);
                    pidStates[pid.Pid] = new PidSimState
                    {
                        Name = pid.Name,
                        CurrentValue = (cfg.Min + cfg.Max) / 2.0,
                    };
                }
            }

            var stopwatch = Stopwatch.StartNew();
            _dataStore.SetSnapshot(BuildSnapshot(stopwatch, pidStates));

            try
            {
                while (!sessionToken.IsCancellationRequested)
                {
                    var schedule = _activeSchedule;

                    if (schedule.Groups.Count == 0)
                    {
                        await Task.Delay(1000, sessionToken);
                        continue;
                    }

                    var minInterval = schedule.Groups.Keys.Min();
                    var iterStart = Environment.TickCount64;
                    var nowMs = stopwatch.ElapsedMilliseconds;

                    simConfig = _simulationStore.Current;

                    // Per-PID scheduling so promoted sensors can run at fastest interval.
                    foreach (var (intervalMs, pids) in schedule.Groups)
                    {
                        foreach (var pid in pids)
                        {
                            if (!pidStates.TryGetValue(pid.Pid, out var state)) continue;

                            var isPromoted = IsPromoted(pid.Pid, nowMs, promotedUntilMs);
                            var effectiveInterval = isPromoted ? minInterval : intervalMs;

                            var shouldPoll = !lastQueriedPidMs.TryGetValue(pid.Pid, out var lastMs)
                                             || nowMs - lastMs >= effectiveInterval;
                            if (!shouldPoll) continue;

                            lastQueriedPidMs[pid.Pid] = nowMs;

                            var cfg = GetPidConfig(pid.Pid, simConfig);
                            var phases = cfg.Phases ?? simConfig.DefaultPhases;
                            if (phases.Count > 0)
                                AdvancePid(state, cfg, phases, rng);
                        }
                    }

                    EvaluateTriggers(schedule, nowMs, pidStates, prevTriggerValues, promotedUntilMs);

                    foreach (var trigger in schedule.Triggers)
                    {
                        if (pidStates.TryGetValue(trigger.WatchedPid.Pid, out var watched))
                            prevTriggerValues[trigger.WatchedPid.Pid] = watched.CurrentValue;
                    }

                    _dataStore.SetSnapshot(BuildSnapshot(stopwatch, pidStates));

                    var elapsed = Environment.TickCount64 - iterStart;
                    var delay = minInterval - elapsed;
                    if (delay > 0)
                        await Task.Delay((int)delay, sessionToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Simulator restarting (config or schedule changed).");
            }
        }
    }

    private static bool IsPromoted(string pidCode, long now, Dictionary<string, long> promotedUntilMs)
        => promotedUntilMs.TryGetValue(pidCode, out var until) && until > now;

    private void EvaluateTriggers(
        PidSchedule schedule,
        long nowMs,
        Dictionary<string, PidSimState> pidStates,
        Dictionary<string, double?> prevTriggerValues,
        Dictionary<string, long> promotedUntilMs)
    {
        if (schedule.Triggers.Count == 0) return;

        var pidIndex = schedule.Groups.Values
            .SelectMany(g => g)
            .GroupBy(p => p.Pid, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        foreach (var trigger in schedule.Triggers)
        {
            var watchCode = trigger.WatchedPid.Pid;
            if (!pidStates.TryGetValue(watchCode, out var watchedState)) continue;
            if (!prevTriggerValues.TryGetValue(watchCode, out var previous) || previous is null) continue;

            var current = watchedState.CurrentValue;
            var delta = current - previous.Value;

            var fires = trigger.Direction switch
            {
                DeltaDirection.Any => Math.Abs(delta) >= trigger.DeltaThreshold,
                DeltaDirection.Increase => delta >= trigger.DeltaThreshold,
                DeltaDirection.Decrease => delta <= -trigger.DeltaThreshold,
                _ => false
            };
            if (!fires) continue;

            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var affected in trigger.AffectedPids)
            {
                foreach (var promotedPid in ResolveCascade(affected, pidIndex, visited))
                {
                    var expiry = nowMs + trigger.DurationMs;
                    promotedUntilMs.TryGetValue(promotedPid.Pid, out var existing);
                    if (expiry <= existing) continue;

                    promotedUntilMs[promotedPid.Pid] = expiry;
                    _logger.LogInformation(
                        "Sim promotion: watched {WatchedPid} changed by {Delta:0.###} ({Prev:0.###} -> {Current:0.###}), promoted {AffectedPid} until {ExpiryMs}ms",
                        trigger.WatchedPid.Pid,
                        delta,
                        previous.Value,
                        current,
                        promotedPid.Pid,
                        expiry);
                }
            }
        }
    }

    /// <summary>
    /// Recursively resolves affected calculated PIDs to concrete ECU PIDs.
    /// </summary>
    private static IEnumerable<IObdPid> ResolveCascade(
        IObdPid pid,
        Dictionary<string, IObdPid> pidIndex,
        HashSet<string> visited)
    {
        if (!visited.Add(pid.Pid))
            yield break;

        if (pid is IEcuPid)
        {
            yield return pid;
            yield break;
        }

        if (pid is ICalculatedPid calcPid)
        {
            foreach (var depCode in calcPid.DependencyPids)
            {
                if (!pidIndex.TryGetValue(depCode, out var depPid)) continue;
                foreach (var resolved in ResolveCascade(depPid, pidIndex, visited))
                    yield return resolved;
            }
        }
    }

    private SimPidConfig GetPidConfig(string pidCode, SimulationDocument doc)
        => doc.Pids.FirstOrDefault(p => p.PidCode == pidCode)
           ?? new SimPidConfig
           {
               PidCode = pidCode,
               Min = _options.DefaultMinValue,
               Max = _options.DefaultMaxValue
           };

    private static void AdvancePid(PidSimState state, SimPidConfig cfg, List<SimPhase> phases, Random rng)
    {
        var phase = phases[state.PhaseIndex];
        var min = Math.Min(cfg.Min, cfg.Max);
        var max = Math.Max(cfg.Min, cfg.Max);
        var range = max - min;

        // Step covers the full range over the phase's tick count (x 1.5 for a natural feel)
        var step = range / Math.Max(1, phase.Ticks * 1.5);

        state.CurrentValue = phase.Direction switch
        {
            SimDirection.Up => Math.Min(max, state.CurrentValue + step * (1.0 + rng.NextDouble() * 0.2)),
            SimDirection.Down => Math.Max(min, state.CurrentValue - step * (1.0 + rng.NextDouble() * 0.2)),
            SimDirection.Flat => Math.Clamp(
                state.CurrentValue + (rng.NextDouble() * 2 - 1) * range * 0.01,
                min, max),
            _ => state.CurrentValue
        };

        state.TicksUsedInPhase++;
        if (state.TicksUsedInPhase >= phase.Ticks)
        {
            state.TicksUsedInPhase = 0;
            state.PhaseIndex = (state.PhaseIndex + 1) % phases.Count;
        }
    }

    private static PidSnapshot BuildSnapshot(Stopwatch sw, Dictionary<string, PidSimState> states)
        => new()
        {
            TimestampMs = sw.ElapsedMilliseconds,
            Values = states.ToDictionary(
                kvp => kvp.Key,
                kvp => (Name: kvp.Value.Name, Value: (double?)kvp.Value.CurrentValue))
        };

    private sealed class PidSimState
    {
        public required string Name { get; init; }
        public double CurrentValue { get; set; }
        public int PhaseIndex { get; set; }
        public int TicksUsedInPhase { get; set; }
    }
}

