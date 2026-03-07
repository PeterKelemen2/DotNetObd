using DotNetObd;
using DotNetObd.Obd;
using DotNetObd.Transport;
using static DotNetObd.Obd.ObdDecoders;

var transport = new SerialTransport("/dev/rfcomm1");

var obd = new ObdClient(transport);

await obd.ConnectAsync();

var rpmRaw = await obd.QueryRawAsync("010C");

var rpm = await obd.QueryPidAsync(StandardPids.EngineRpm);

var customRpmPid = new ObdPid<int>("01", "0C", bytes => TwoBytes(bytes, scale: 0.25));
var customRpm = await obd.QueryPidAsync(customRpmPid);

Console.WriteLine(rpmRaw);
Console.WriteLine(rpm);
Console.WriteLine(customRpm);