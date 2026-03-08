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

        // Store in cache
        _latestValues[pid.Pid] = value;
        return value;
    }
    
    /// <summary>
    /// Get the last known value of a PID (without querying ECU)
    /// </summary>
    public double? GetLastValue(string pid) => _latestValues.TryGetValue(pid, out var val) ? val : null;
    
    /// <summary>
    /// Polls the schedule once, respecting intervals.
    /// </summary>
    public async Task<PidSnapshot> PollSchedulerAsync(PidSchedule schedule, Stopwatch? stopwatch = null)
    {
        if (stopwatch == null) stopwatch = Stopwatch.StartNew();

        var now = stopwatch.ElapsedMilliseconds;
        bool updated = false;
        var snapshot = new PidSnapshot
        {
            TimestampMs = now,
            Values = new Dictionary<string, double?>()
        };

        foreach (var group in schedule.Groups)
        {
            int interval = group.Key;
            if (!_lastQueried.TryGetValue(interval, out var last) || now - last >= interval)
            {
                foreach (var pid in group.Value)
                {
                    try
                    {
                        Console.WriteLine($"Polling '{pid.Pid}' ...");
                        var value = await QueryAsync(pid);
                        snapshot.Values[pid.Pid] = value;
                        updated = true;
                        Console.WriteLine($"Polled '{pid.Pid}'");
                    }
                    catch (PidException)
                    {
                        snapshot.Values[pid.Pid] = null;
                    }
                }

                _lastQueried[interval] = now;
            }
            else
            {
                // Copy cached values for non-updated PIDs
                foreach (var pid in group.Value)
                    snapshot.Values[pid.Pid] = GetLastValue(pid.Pid);
            }
        }
        
        snapshot.PrintSnapshot();
        return snapshot;
    }
}