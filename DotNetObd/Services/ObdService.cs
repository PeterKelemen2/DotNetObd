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

    // Stores the latest PID values
    private readonly Dictionary<string, double?> _latestValues = new();
    private readonly Dictionary<int, long> _lastQueried = new();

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
                // Calculated PID reads from the cached values
                value = calcPid.Decoder(_latestValues);
                break;

            case IEcuPid ecuPid:
                // Standard PID queries the car
                var raw = await _client.QueryPidAsync(ecuPid);
                value = raw == null ? null : Convert.ToDouble(raw);
                break;

            default:
                throw new InvalidOperationException($"Unsupported PID type: {pid.GetType().Name}");
        }

        // Store in cache if there is a value
        if (value.HasValue)
            _latestValues[pid.Pid] = value;

        return value ?? (_latestValues.TryGetValue(pid.Pid, out var cached) ? cached : null);
    }

    /// <summary>
    /// Get the last known value of a PID (without querying ECU).
    /// </summary>
    public double? GetLastValue(string pid) => _latestValues.TryGetValue(pid, out var val) ? val : null;

    /// <summary>
    /// Polls the schedule once, respecting each group's interval.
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
            foreach (var pid in group.Value)
                snapshot.Values[pid.Pid] = (pid.Name, GetLastValue(pid.Pid));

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
                        snapshot.Values[pid.Pid] = (pid.Name, value);
                    }
                    catch (PidException)
                    {
                        // leave previous value in snapshot (prefilled)
                    }
                    catch (TransportException)
                    {
                        // leave previous value; caller can decide to abort if needed
                    }
                }

                _lastQueried[interval] = now;
            }
        }

        return snapshot;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _client.Dispose();
    }
}