using System.Diagnostics;
using DotNetObd;
using DotNetObd.Exceptions;
using DotNetObd.Obd;
using DotNetObd.Transport;
using static DotNetObd.Obd.ObdDecoders;

var transport = new SerialTransport("/dev/rfcomm1", 115200);
var obd = new ObdClient(transport);
await obd.ConnectAsync();

// Column headers
Console.WriteLine(
    $"{"Time",8} | {"RPM",5} | {"Speed",5} | {"Coolant",7} | {"Load",5} | {"Throttle",8} | {"MAF",5}"
);

var stopwatchFast = Stopwatch.StartNew();
int fastCount = 0;
long lastSlowUpdate = 0;

var slowIntervalMs = 2000; // update slow sensors every 2s
var slowResults = new Dictionary<string, int?>();

var fastPids = new[]
{
    StandardPids.EngineRpm, 
    StandardPids.VehicleSpeed
};
var slowPids = new[]
{
    StandardPids.CoolantTemp, 
    StandardPids.EngineLoad, 
    StandardPids.ThrottlePosition, 
    StandardPids.MassAirFlow
};

while (true)
{
    var results = new Dictionary<string, int?>();

    // Query fast sensors
    foreach (var pid in fastPids)
    {
        try
        {
            var value = await obd.QueryPidAsync(pid);
            results[pid.Pid] = value;
        }
        catch (PidException)
        {
            results[pid.Pid] = null;
        }
    }

    // Query slow sensors only every slowIntervalMs
    if (stopwatchFast.ElapsedMilliseconds - lastSlowUpdate >= slowIntervalMs)
    {
        foreach (var pid in slowPids)
        {
            try
            {
                var value = await obd.QueryPidAsync(pid);
                slowResults[pid.Pid] = value;
            }
            catch (PidException)
            {
                slowResults[pid.Pid] = null;
            }
        }

        lastSlowUpdate = stopwatchFast.ElapsedMilliseconds;
    }

    // Merge fast and slow results for logging
    foreach (var pid in slowPids)
    {
        results[pid.Pid] = slowResults.ContainsKey(pid.Pid) ? slowResults[pid.Pid] : null;
    }

    // Log the row
    var timeMs = stopwatchFast.ElapsedMilliseconds;
    Console.WriteLine(
        $"{timeMs,8}ms | " +
        $"{(results[StandardPids.EngineRpm.Pid]?.ToString() ?? "NA"),5} | " +
        $"{(results[StandardPids.VehicleSpeed.Pid]?.ToString() ?? "NA"),5} | " +
        $"{(results[StandardPids.CoolantTemp.Pid]?.ToString() ?? "NA"),7} | " +
        $"{(results[StandardPids.EngineLoad.Pid]?.ToString() ?? "NA"),5} | " +
        $"{(results[StandardPids.ThrottlePosition.Pid]?.ToString() ?? "NA"),8} | " +
        $"{(results[StandardPids.MassAirFlow.Pid]?.ToString() ?? "NA"),5}"
    );

    // Count for fast polling rate
    fastCount++;

    if (stopwatchFast.ElapsedMilliseconds >= 1000)
    {
        Console.WriteLine($"Fast sensors polling rate: {fastCount} Hz");
        fastCount = 0;
        stopwatchFast.Restart();
    }
}