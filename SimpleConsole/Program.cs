using System.Diagnostics;
using DotNetObd.Obd.Models;
using DotNetObd.Obd.Pids;
using DotNetObd.Services;
using DotNetObd.Transport;

var transport = new SerialTransport("/dev/rfcomm1", 115200);
using var obdService = await ObdService.CreateAsync(transport);

var schedule = new PidSchedule()
    .AddGroup(200, StandardPids.EngineRpm, StandardPids.VehicleSpeed)
    .AddGroup(2000,
        StandardPids.CoolantTemp,
        StandardPids.EngineLoad,
        StandardPids.ThrottlePosition,
        StandardPids.MassAirFlow,
        CalculatedPids.FuelFlowPid,
        CalculatedPids.FuelPer100KmPid)
    // On a sharp RPM increase (e.g. acceleration) → poll engine sensors fast for 3 s
    .AddTrigger(StandardPids.EngineRpm, 
        deltaThreshold: 600, 
        DeltaDirection.Increase, 
        durationMs: 3000,
        StandardPids.MassAirFlow, StandardPids.ThrottlePosition, StandardPids.EngineLoad, CalculatedPids.FuelPer100KmPid)
    // On a sharp RPM drop (e.g. deceleration / gear change) → poll for 2 s
    .AddTrigger(StandardPids.EngineRpm, 
        deltaThreshold: 500, 
        DeltaDirection.Decrease, 
        durationMs: 2000,
        StandardPids.MassAirFlow, StandardPids.ThrottlePosition, StandardPids.EngineLoad);

Console.WriteLine(schedule);

var stopwatch = Stopwatch.StartNew();
var minInterval = schedule.Groups.Keys.Min();

var initialSnapshot = await obdService.PollSchedulerAsync(schedule, stopwatch, forceQueryAll: true);
initialSnapshot.PrintHeader();

while (true)
{
    var startMs = Environment.TickCount64;

    var snapshot = await obdService.PollSchedulerAsync(schedule, stopwatch);
    snapshot.PrintSnapshot();

    var elapsed = Environment.TickCount64 - startMs;
    var delay = minInterval - elapsed;
    if (delay > 0)
        await Task.Delay((int)delay);
}
