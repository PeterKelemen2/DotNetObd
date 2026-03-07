using DotNetObd;
using DotNetObd.Obd;
using DotNetObd.Transport;

var transport = new SerialTransport("/dev/rfcomm1");

var obd = new ObdClient(transport);

await obd.ConnectAsync();

var rpmRaw = await obd.QueryRawAsync("010C");

Console.WriteLine(rpmRaw);