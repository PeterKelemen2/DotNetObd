using DotNetObd.Obd.Models;

namespace DotNetObd.Obd.Pids;

using static ObdDecoders;

public static class StandardPids
{
    public static readonly ObdPid<int> EngineRpm =
        new ("01", "0C", bytes => TwoBytes(bytes, scale: 0.25));

    public static readonly ObdPid<float> VehicleSpeed =
        new("01", "0D", bytes => Float(bytes));

    public static readonly ObdPid<int> CoolantTemp =
        new ("01", "05", bytes => SingleByte(bytes, offset: -40));

    public static readonly ObdPid<float> ThrottlePosition =
        new("01", "11", bytes => Float(bytes, scale: 100f / 255f));

    public static readonly ObdPid<float> EngineLoad =
        new("01", "04", bytes => Float(bytes, scale: 100f / 255f));

    public static readonly ObdPid<float> MassAirFlow =
        new ("01", "10", bytes => FloatTwoBytes(bytes, scale: 0.01f)); // grams/sec
}