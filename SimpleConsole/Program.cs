using System.Diagnostics;
using DotNetObd;
using DotNetObd.Exceptions;
using DotNetObd.Obd;
using DotNetObd.Transport;
using static DotNetObd.Obd.ObdDecoders;

var transport = new SerialTransport("/dev/rfcomm1");

var obd = new ObdClient(transport);

await obd.ConnectAsync();


var rpm = await obd.QueryPidAsync(StandardPids.EngineRpm);

// var rpmRaw = await obd.QueryRawAsync("010C");

// var customRpmPid = new ObdPid<int>("01", "0C", bytes => TwoBytes(bytes, scale: 0.25));
// var customRpm = await obd.QueryPidAsync(customRpmPid);

Console.WriteLine($"RPM: {rpm}");
// Console.WriteLine($"RPM raw: {rpmRaw}");
// Console.WriteLine($"RPM custom: {customRpm}");
int count = 0;
var stopwatch = Stopwatch.StartNew();

var pids = new[]
{
    StandardPids.EngineRpm,
    StandardPids.VehicleSpeed,
    StandardPids.CoolantTemp
};

while (true)
{
    var results = new Dictionary<string, int?>();

    foreach (var pid in pids)
    {
        try
        {
            var value = await obd.QueryPidAsync(pid);
            results[pid.Pid] = value;
        }
        catch (PidException)
        {
            // Skip cycles where PID returns NO DATA or parsing fails
            results[pid.Pid] = null;
        }
    }

    Console.WriteLine($"RPM: {results[pids[0].Pid]}, Speed: {results[pids[1].Pid]}, Coolant: {results[pids[2].Pid]}");

    count++;

    if (stopwatch.ElapsedMilliseconds >= 1000)
    {
        Console.WriteLine($"Polling rate: {count} query sets/sec");
        count = 0;
        stopwatch.Restart();
    }

}