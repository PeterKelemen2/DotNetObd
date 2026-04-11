using System.Diagnostics;
using DotNetObd.Api.Models;
using DotNetObd.Obd.Models;
using DotNetObd.Services;
using DotNetObd.Transport;

namespace DotNetObd.Api.Services;

public class ObdBackgroundService : BackgroundService
{
    private const int ReconnectDelaySeconds = 5;

    private readonly ObdSettingsStore _settingsStore;
    private readonly ObdDataStore _store;
    private readonly ScheduleStore _scheduleStore;
    private readonly SimulationStore _simulationStore;
    private readonly ILogger<ObdBackgroundService> _logger;

    private volatile PidSchedule _activeSchedule = new();

    // Replaced atomically when settings change to cancel the current session.
    private CancellationTokenSource _settingsChangedCts = new();

    public ObdBackgroundService(
        ObdSettingsStore settingsStore,
        ObdDataStore store,
        ScheduleStore scheduleStore,
        SimulationStore simulationStore,
        ILogger<ObdBackgroundService> logger)
    {
        _settingsStore = settingsStore;
        _store = store;
        _scheduleStore = scheduleStore;
        _simulationStore = simulationStore;
        _logger = logger;

        _scheduleStore.Changed += () => _activeSchedule = _scheduleStore.BuildPidSchedule();

        // Both settings changes and test-mode toggles cancel the current session.
        Action cancelSession = () =>
        {
            var old = Interlocked.Exchange(ref _settingsChangedCts, new CancellationTokenSource());
            old.Cancel();
            old.Dispose();
        };
        _settingsStore.Changed += cancelSession;
        _simulationStore.Changed += cancelSession;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            // Idle while test mode is active — SimulatorBackgroundService drives the data store.
            if (_simulationStore.IsTestModeEnabled)
            {
                using var idleCts = CancellationTokenSource.CreateLinkedTokenSource(
                    stoppingToken, _settingsChangedCts.Token);
                try { await Task.Delay(Timeout.Infinite, idleCts.Token); }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                catch (OperationCanceledException) { /* test mode toggled off or settings changed */ }
                continue;
            }

            var settings = _settingsStore.Current;

            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(
                stoppingToken, _settingsChangedCts.Token);
            var sessionToken = linkedCts.Token;

            _store.SetStatus(ConnectionStatus.Connecting);
            _logger.LogInformation("Connecting to OBD adapter on {Port}...", settings.SerialPort);

            try
            {
                var transport = new SerialTransport(settings.SerialPort, settings.BaudRate);
                using var obdService = await ObdService.CreateAsync(transport);

                _store.SetStatus(ConnectionStatus.Connected);
                _store.SetLastConnectedAt(DateTimeOffset.UtcNow);
                _logger.LogInformation("Connected to OBD adapter.");

                _activeSchedule = _scheduleStore.BuildPidSchedule();

                var stopwatch = Stopwatch.StartNew();

                if (_activeSchedule.Groups.Count > 0)
                {
                    var initial = await obdService.PollSchedulerAsync(_activeSchedule, stopwatch, forceQueryAll: true);
                    _store.SetSnapshot(initial);
                }

                while (!sessionToken.IsCancellationRequested)
                {
                    var schedule = _activeSchedule;

                    if (schedule.Groups.Count == 0)
                    {
                        await Task.Delay(1000, sessionToken);
                        continue;
                    }

                    var minInterval = schedule.Groups.Keys.Min();
                    var startMs = Environment.TickCount64;

                    var snapshot = await obdService.PollSchedulerAsync(schedule, stopwatch);
                    _store.SetSnapshot(snapshot);

                    var elapsed = Environment.TickCount64 - startMs;
                    var delay = minInterval - elapsed;
                    if (delay > 0)
                        await Task.Delay((int)delay, sessionToken);
                }

                if (stoppingToken.IsCancellationRequested)
                    break;

                _logger.LogInformation("Settings changed — reconnecting with new adapter settings.");
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (OperationCanceledException)
            {
                // Settings changed mid-connection — reconnect immediately.
                _logger.LogInformation("Settings changed — reconnecting with new adapter settings.");
            }
            catch (Exception ex)
            {
                _logger.LogError("OBD connection lost ({Error}). Reconnecting in {Delay}s...", ex.Message, ReconnectDelaySeconds);
                _store.SetStatus(ConnectionStatus.Reconnecting);

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(ReconnectDelaySeconds), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }
}
