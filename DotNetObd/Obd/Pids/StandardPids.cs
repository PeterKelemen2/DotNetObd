using DotNetObd.Obd.Models;
using DotNetObd.Obd;

namespace DotNetObd.Obd.Pids;

using static ObdDecoders;

/// <summary>
/// Built-in OBD-II Mode 01 PIDs covering the most common sensor readings.
/// </summary>
public static class StandardPids
{
    /// <summary>Engine speed. Formula: (256A+B)/4. Unit: RPM.</summary>
    [ObdPidInfo("0C")]
    public static readonly ObdPid<float> EngineRpm =
        new("01", "0C", "RPM", "rpm", PidFormatHint.Integer, bytes => FloatTwoBytes(bytes, scale: 0.25));

    /// <summary>Vehicle speed. Unit: km/h.</summary>
    [ObdPidInfo("0D")]
    public static readonly ObdPid<float> VehicleSpeed =
        new("01", "0D", "Speed", "km/h", PidFormatHint.Integer, bytes => Float(bytes));

    /// <summary>Engine coolant temperature. Formula: A-40. Unit: degC.</summary>
    [ObdPidInfo("05")]
    public static readonly ObdPid<int> CoolantTemp =
        new("01", "05", "Coolant Temp", "degC", PidFormatHint.Integer, bytes => SingleByte(bytes, offset: -40));

    /// <summary>Intake air temperature. Formula: A-40. Unit: degC.</summary>
    [ObdPidInfo("0F")]
    public static readonly ObdPid<int> IntakeAirTemp =
        new("01", "0F", "Intake Air Temp", "degC", PidFormatHint.Integer, bytes => SingleByte(bytes, offset: -40));

    /// <summary>Throttle position. Unit: % (0-100).</summary>
    [ObdPidInfo("11")]
    public static readonly ObdPid<float> ThrottlePosition =
        new("01", "11", "Throttle", "%", PidFormatHint.Percent, bytes => Float(bytes, scale: 100f / 255f));

    /// <summary>Calculated engine load. Unit: % (0-100).</summary>
    [ObdPidInfo("04")]
    public static readonly ObdPid<float> EngineLoad =
        new("01", "04", "Engine Load", "%", PidFormatHint.Percent, bytes => Float(bytes, scale: 100f / 255f));

    /// <summary>Mass air flow rate. Unit: g/s.</summary>
    [ObdPidInfo("10")]
    public static readonly ObdPid<float> MassAirFlow =
        new("01", "10", "MAF", "g/s", PidFormatHint.TwoDecimals, bytes => FloatTwoBytes(bytes, scale: 0.01f));

    /// <summary>Fuel level input. Formula: 100/255 * A. Unit: %.</summary>
    [ObdPidInfo("2F")]
    public static readonly ObdPid<float> FuelLevel =
        new("01", "2F", "Fuel Level", "%", PidFormatHint.Percent, bytes => Float(bytes, scale: 100f / 255f));
}