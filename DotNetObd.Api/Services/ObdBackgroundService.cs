using System.Diagnostics;
using DotNetObd.Api.Configuration;
using DotNetObd.Api.Models;
using DotNetObd.Obd.Models;
using DotNetObd.Services;
using DotNetObd.Transport;
using Microsoft.Extensions.Options;

namespace DotNetObd.Api.Services;

public class ObdBackgroundService : BackgroundService
{
    private const int ReconnectDelaySeconds = 5;

    private readonly ObdOptions _options;
    private readonly ObdDataStore _store;
    private readonly ScheduleStore _scheduleStore;
    private readonly ILogger<ObdBackgroundService> _logger;

    // Hot-swappable schedule reference; updated by ScheduleStore.Changed on any thread.
    private volatile PidSchedule _activeSchedule = new();

    public ObdBackgroundService(
        IOptions<ObdOptions> options,
        ObdDataStore store,
        ScheduleStore scheduleStore,
        ILogger<ObdBackgroundService> logger)
    {
        _options = options.Value;
        _store = store;
        _scheduleStore = scheduleStore;
        _logger = logger;

        _scheduleStore.Changed += () => _activeSchedule = _scheduleStore.BuildPidSchedule();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            _store.SetStatus(ConnectionStatus.Connecting);
            _logger.LogInformation("Connecting to OBD adapter on {Port}...", _options.SerialPort);

            try
            {
                var transport = new SerialTransport(_options.SerialPort, _options.BaudRate);
                using var obdService = await ObdService.CreateAsync(transport);

                _store.SetStatus(ConnectionStatus.Connected);
                _store.SetLastConnectedAt(DateTimeOffset.UtcNow);
                _logger.LogInformation("Connected to OBD adapter.");

                // Build the schedule from the store; the Changed handler keeps it up to date.
                _activeSchedule = _scheduleStore.BuildPidSchedule();

                var stopwatch = Stopwatch.StartNew();

                // Force an initial poll if the schedule already has groups.
                if (_activeSchedule.Groups.Count > 0)
                {
                    var initial = await obdService.PollSchedulerAsync(_activeSchedule, stopwatch, forceQueryAll: true);
                    _store.SetSnapshot(initial);
                }

                while (!stoppingToken.IsCancellationRequested)
                {
                    var schedule = _activeSchedule; // read volatile reference once per iteration

                    if (schedule.Groups.Count == 0)
                    {
                        await Task.Delay(1000, stoppingToken);
                        continue;
                    }

                    var minInterval = schedule.Groups.Keys.Min();
                    var startMs = Environment.TickCount64;

                    var snapshot = await obdService.PollSchedulerAsync(schedule, stopwatch);
                    _store.SetSnapshot(snapshot);

                    var elapsed = Environment.TickCount64 - startMs;
                    var delay = minInterval - elapsed;
                    if (delay > 0)
                        await Task.Delay((int)delay, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "OBD connection lost. Reconnecting in {Delay}s...", ReconnectDelaySeconds);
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
