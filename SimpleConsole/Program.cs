using System.Diagnostics;
using DotNetObd.Obd.Models;
using DotNetObd.Obd.Pids;
using DotNetObd.Services;
using DotNetObd.Transport;

var transport = new SerialTransport("/dev/rfcomm1", 115200);
await ObdService.InitializeAsync(transport);

var schedule = new PidSchedule()
    .AddGroup(200, StandardPids.EngineRpm, StandardPids.VehicleSpeed)
    .AddGroup(2000, 
        StandardPids.CoolantTemp, 
        StandardPids.EngineLoad, 
        StandardPids.ThrottlePosition, 
        StandardPids.MassAirFlow,
        CalculatedPids.FuelFlowPid,
        CalculatedPids.FuelPer100KmPid);

Console.WriteLine(schedule);

var stopwatch = Stopwatch.StartNew();
var minInterval = schedule.Groups.Keys.Min();

var initialSnapshot = await ObdService.Instance.PollSchedulerAsync(schedule, stopwatch);
initialSnapshot.PrintHeader();

while (true)
{
    var startMs = Environment.TickCount64;

    // Poll all PIDs according to schedule
    var snapshot = await ObdService.Instance.PollSchedulerAsync(schedule, stopwatch);

    // Print the snapshot
    snapshot.PrintSnapshot();

    // Wait until min interval has passed
    var elapsed = Environment.TickCount64 - startMs;
    var delay = minInterval - elapsed;
    if (delay > 0)
        await Task.Delay((int)delay);
}