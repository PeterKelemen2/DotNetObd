using System.Diagnostics;
using DotNetObd.Exceptions;
using DotNetObd.Obd.Interfaces;
using DotNetObd.Obd.Models;
using DotNetObd.Transport;

namespace DotNetObd.Services;

public sealed class ObdService
{
    private static ObdService? _instance;
    public static ObdService Instance => 
        _instance ?? throw new InvalidOperationException("ObdService not initialized. Call InitializeAsync first.");

    private ObdClient? _client;

    // Stores the latest PID values
    private readonly Dictionary<string, double?> _latestValues = new();
    private readonly Dictionary<int, long> _lastQueried = new();

    private ObdService() { }

    /// <summary>
    /// Controlled initialization
    /// </summary>
    public static async Task InitializeAsync(ITransport transport)
    {
        Console.WriteLine("Initializing OBD Service...");
        
        if (_instance != null)
            throw new InvalidOperationException("ObdService already initialized.");

        var service = new ObdService();
        service._client = new ObdClient(transport);
        await service._client.ConnectAsync();
        _instance = service;
        
        Console.WriteLine("OBD Service Initialized!");
    }

    /// <summary>
    /// Query a PID, update the cache, and return its value.
    /// </summary>
    public async Task<double?> QueryAsync(IObdPid pid)
    {
        if (_client == null)
            throw new InvalidOperationException("OBD service not initialized.");

        double? value;

        switch (pid)
        {
            case CalculatedPid<double> calcPid:
                // Calculated PID reads from the cached values
                value = calcPid.Decoder(_latestValues);
                break;

            default:
                // Standard PID queries the car
                var raw = await _client.QueryPidAsync(pid);
                value = raw == null ? null : Convert.ToDouble(raw);
                break;
        }

        // Store in cache if there is value
        if (value.HasValue)
        {
            _latestValues[pid.Pid] = value;
        }
        return value ?? (_latestValues.TryGetValue(pid.Pid, out var cached) ? cached : null);
        
    }
    
    /// <summary>
    /// Get the last known value of a PID (without querying ECU)
    /// </summary>
    public double? GetLastValue(string pid) => _latestValues.TryGetValue(pid, out var val) ? val : null;
    
    /// <summary>
    /// Polls the schedule once, respecting intervals.
    /// </summary>
    public async Task<PidSnapshot> PollSchedulerAsync(
        PidSchedule schedule, 
        Stopwatch stopwatch,
        bool forceQueryAll = false)
    {
        if (stopwatch == null) throw new ArgumentNullException(nameof(stopwatch));

        var now = stopwatch.ElapsedMilliseconds;
        var snapshot = new PidSnapshot
        {
            TimestampMs = now,
            Values = new Dictionary<string, (string Name, double? Value)>()
        };

        // Prefill snapshot with cached values for all PIDs
        foreach (var group in schedule.Groups)
        {
            foreach (var pid in group.Value)
            {
                snapshot.Values[pid.Pid] = (pid.Name, GetLastValue(pid.Pid));
            }
        }

        // Iterate over schedule groups
        foreach (var group in schedule.Groups)
        {
            int interval = group.Key;
            bool shouldPoll = forceQueryAll || !_lastQueried.TryGetValue(interval, out var last) || now - last >= interval;

            if (shouldPoll)
            {
                foreach (var pid in group.Value)
                {
                    try
                    {
                        var value = await QueryAsync(pid);
                        snapshot.Values[pid.Pid] = (pid.Name, value); // update snapshot
                    }
                    catch (PidException)
                    {
                        // leave previous value in snapshot (prefilled)
                    }
                }

                _lastQueried[interval] = now;
            }
            // else: keep the prefilled cached values in snapshot
        }

        return snapshot;
    }
}