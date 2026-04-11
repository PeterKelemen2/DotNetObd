using System.Diagnostics;
using DotNetObd.Api.Models;
using DotNetObd.Obd.Models;

namespace DotNetObd.Api.Services;

/// <summary>
/// Drives <see cref="ObdDataStore"/> with synthetic values when test mode is active.
/// Uses the active <see cref="PidSchedule"/> for timing (each group's IntervalMs is
/// respected) and per-PID phase configs (up → flat → down cycling) from
/// <see cref="SimulationStore"/>.
/// </summary>
public class SimulatorBackgroundService : BackgroundService
{
    private readonly SimulationStore _simulationStore;
    private readonly ScheduleStore _scheduleStore;
    private readonly ObdDataStore _dataStore;
    private readonly ILogger<SimulatorBackgroundService> _logger;

    private volatile PidSchedule _activeSchedule = new();
    private CancellationTokenSource _restartCts = new();

    public SimulatorBackgroundService(
        SimulationStore simulationStore,
        ScheduleStore scheduleStore,
        ObdDataStore dataStore,
        ILogger<SimulatorBackgroundService> logger)
    {
        _simulationStore = simulationStore;
        _scheduleStore = scheduleStore;
        _dataStore = dataStore;
        _logger = logger;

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
                catch (OperationCanceledException) { /* test mode toggled or stopping */ }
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
            var pidStates = new Dictionary<string, PidSimState>();
            var groupLastPolledMs = new Dictionary<int, long>();

            foreach (var (intervalMs, pids) in _activeSchedule.Groups)
            {
                groupLastPolledMs[intervalMs] = -intervalMs; // fire immediately on first tick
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

                    foreach (var (intervalMs, pids) in schedule.Groups)
                    {
                        var lastPolled = groupLastPolledMs.GetValueOrDefault(intervalMs, -intervalMs);
                        if (nowMs - lastPolled < intervalMs) continue;

                        groupLastPolledMs[intervalMs] = nowMs;

                        foreach (var pid in pids)
                        {
                            if (!pidStates.TryGetValue(pid.Pid, out var state)) continue;
                            var cfg = GetPidConfig(pid.Pid, simConfig);
                            var phases = cfg.Phases ?? simConfig.DefaultPhases;
                            if (phases.Count > 0)
                                AdvancePid(state, cfg, phases, rng);
                        }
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

    // ── value simulation ──────────────────────────────────────────────────────

    private static SimPidConfig GetPidConfig(string pidCode, SimulationDocument doc)
        => doc.Pids.FirstOrDefault(p => p.PidCode == pidCode)
           ?? new SimPidConfig { PidCode = pidCode, Min = 0, Max = 100 };

    private static void AdvancePid(PidSimState state, SimPidConfig cfg, List<SimPhase> phases, Random rng)
    {
        var phase = phases[state.PhaseIndex];
        var range = cfg.Max - cfg.Min;
        // Step covers the full range over the phase's tick count (× 1.5 for a natural feel)
        var step = range / Math.Max(1, phase.Ticks * 1.5);

        state.CurrentValue = phase.Direction switch
        {
            SimDirection.Up   => Math.Min(cfg.Max, state.CurrentValue + step * (1.0 + rng.NextDouble() * 0.2)),
            SimDirection.Down => Math.Max(cfg.Min, state.CurrentValue - step * (1.0 + rng.NextDouble() * 0.2)),
            SimDirection.Flat => Math.Clamp(
                state.CurrentValue + (rng.NextDouble() * 2 - 1) * range * 0.01,
                cfg.Min, cfg.Max),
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

    // ── per-PID mutable state ─────────────────────────────────────────────────

    private sealed class PidSimState
    {
        public required string Name { get; init; }
        public double CurrentValue  { get; set; }
        public int    PhaseIndex    { get; set; }
        public int    TicksUsedInPhase { get; set; }
    }
}

