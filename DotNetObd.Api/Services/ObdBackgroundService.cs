using System.Diagnostics;
using DotNetObd.Api.Configuration;
using DotNetObd.Api.Models;
using DotNetObd.Obd.Models;
using DotNetObd.Obd.Pids;
using DotNetObd.Services;
using DotNetObd.Transport;
using Microsoft.Extensions.Options;

namespace DotNetObd.Api.Services;

public class ObdBackgroundService : BackgroundService
{
    private const int ReconnectDelaySeconds = 5;

    private readonly ObdOptions _options;
    private readonly ObdDataStore _store;
    private readonly ILogger<ObdBackgroundService> _logger;

    public ObdBackgroundService(
        IOptions<ObdOptions> options,
        ObdDataStore store,
        ILogger<ObdBackgroundService> logger)
    {
        _options = options.Value;
        _store = store;
        _logger = logger;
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

                var schedule = BuildSchedule();
                var stopwatch = Stopwatch.StartNew();
                var minInterval = schedule.Groups.Keys.Min();

                var initial = await obdService.PollSchedulerAsync(schedule, stopwatch, forceQueryAll: true);
                _store.SetSnapshot(initial);

                while (!stoppingToken.IsCancellationRequested)
                {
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

    private static PidSchedule BuildSchedule() => new PidSchedule()
        .AddGroup(200, StandardPids.EngineRpm, StandardPids.VehicleSpeed)
        .AddGroup(2000,
            StandardPids.CoolantTemp,
            StandardPids.EngineLoad,
            StandardPids.ThrottlePosition,
            StandardPids.MassAirFlow,
            CalculatedPids.FuelFlowPid,
            CalculatedPids.FuelPer100KmPid)
        .AddTrigger(StandardPids.EngineRpm,
            deltaThreshold: 600,
            DeltaDirection.Increase,
            durationMs: 3000,
            StandardPids.MassAirFlow, StandardPids.ThrottlePosition, StandardPids.EngineLoad, CalculatedPids.FuelPer100KmPid)
        .AddTrigger(StandardPids.EngineRpm,
            deltaThreshold: 500,
            DeltaDirection.Decrease,
            durationMs: 2000,
            StandardPids.MassAirFlow, StandardPids.ThrottlePosition, StandardPids.EngineLoad);
}

