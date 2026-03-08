using System.Diagnostics;
using DotNetObd;
using DotNetObd.Exceptions;
using DotNetObd.Obd;
using DotNetObd.Transport;

var transport = new SerialTransport("/dev/rfcomm1", 115200);
var obd = new ObdClient(transport);
await obd.ConnectAsync();

// Column headers
Console.WriteLine(
    $"{"Time",8} | {"RPM",5} | {"Speed",5} | {"Coolant",7} | {"Load",5} | {"Throttle",8} | {"MAF",5}"
);
var results = new Dictionary<string, double?>();

var pidGroups = new Dictionary<int, List<IObdPid>>()
{
    [200] = new()
    {
        StandardPids.EngineRpm, 
        StandardPids.VehicleSpeed
    },
    [2000] = new()
    {
        StandardPids.CoolantTemp, 
        StandardPids.EngineLoad, 
        StandardPids.ThrottlePosition, 
        StandardPids.MassAirFlow
    }
};


var stopwatch = Stopwatch.StartNew();
var lastQueried = new Dictionary<int, long>();

while(true)
{
    var now = stopwatch.ElapsedMilliseconds;
    bool updated = false; // flag to know if any PID was queried

    foreach (var group in pidGroups)
    {
        int interval = group.Key;
        if (!lastQueried.ContainsKey(interval) || now - lastQueried[interval] >= interval)
        {
            foreach (var pid in group.Value)
            {
                try
                {
                    var rawValue = await obd.QueryPidAsync(pid);
                    results[pid.Pid] = Convert.ToDouble(rawValue);
                }
                catch (PidException)
                {
                    results[pid.Pid] = null;
                }
                finally
                {
                    updated = true;
                }
            }
            lastQueried[interval] = now;
        }
    }
    
    if (updated)
    {
        Console.WriteLine(
            $"{now,8}ms | " +
            $"{(results[StandardPids.EngineRpm.Pid]?.ToString("0") ?? "NA"),5} | " +
            $"{(results[StandardPids.VehicleSpeed.Pid]?.ToString("0") ?? "NA"),5} | " +
            $"{(results[StandardPids.CoolantTemp.Pid]?.ToString("0") ?? "NA"),7} | " +
            $"{(results[StandardPids.EngineLoad.Pid]?.ToString("0.0") ?? "NA"),5} | " +
            $"{(results[StandardPids.ThrottlePosition.Pid]?.ToString("0.0") ?? "NA"),8} | " +
            $"{(results[StandardPids.MassAirFlow.Pid]?.ToString("0.00") ?? "NA"),6}"
        );
    }
    
    await Task.Delay(10); // tiny sleep to reduce CPU
}