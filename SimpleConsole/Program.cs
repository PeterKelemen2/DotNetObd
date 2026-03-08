using DotNetObd.Obd.Models;
using DotNetObd.Obd.Pids;
using DotNetObd.Services;
using DotNetObd.Transport;

var transport = new SerialTransport("/dev/rfcomm1", 115200);
await ObdService.InitializeAsync(transport);

// Column headers
Console.WriteLine(
    $"{"Time",8} | {"RPM",5} | {"Speed",5} | {"Coolant",7} | {"Load",5} | {"Throttle",8} | {"MAF",5} | {"L/h", 5}"
);

var schedule = new PidSchedule()
    .AddGroup(200, StandardPids.EngineRpm, StandardPids.VehicleSpeed)
    .AddGroup(2000, 
        StandardPids.CoolantTemp, 
        StandardPids.EngineLoad, 
        StandardPids.ThrottlePosition, 
        StandardPids.MassAirFlow,
        CalculatedPids.FuelFlowPid,
        CalculatedPids.FuelPer100KmPid);



var initialSnapshot = await ObdService.Instance.PollSchedulerAsync(schedule);
initialSnapshot.PrintHeader();

while (true)
{
    var snapshot = await ObdService.Instance.PollSchedulerAsync(schedule);

    snapshot.PrintSnapshot();

    await Task.Delay(10);
}