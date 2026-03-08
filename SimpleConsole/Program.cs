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

var initialSnapshot = await ObdService.Instance.PollSchedulerAsync(schedule);
initialSnapshot.PrintHeader();

while (true)
{
    var snapshot = await ObdService.Instance.PollSchedulerAsync(schedule);

    snapshot.PrintSnapshot();

    await Task.Delay(10);
}