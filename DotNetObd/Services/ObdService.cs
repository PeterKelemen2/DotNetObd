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

    private ObdService() { }

    /// <summary>
    /// Controlled initialization
    /// </summary>
    public static async Task InitializeAsync(ITransport transport)
    {
        if (_instance != null)
            throw new InvalidOperationException("ObdService already initialized.");

        var service = new ObdService();
        service._client = new ObdClient(transport);
        await service._client.ConnectAsync();
        _instance = service;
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
}