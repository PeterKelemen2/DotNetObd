namespace DotNetObd.Obd;

using static ObdDecoders;

public static class StandardPids
{
    public static readonly ObdPid<int> EngineRpm =
        new ObdPid<int>("01", "0C", bytes => TwoBytes(bytes, scale: 0.25));

    public static readonly ObdPid<int> VehicleSpeed =
        new ObdPid<int>("01", "0D", bytes => SingleByte(bytes));

    public static readonly ObdPid<int> CoolantTemp =
        new ObdPid<int>("01", "05", bytes => SingleByte(bytes, offset: -40));
}