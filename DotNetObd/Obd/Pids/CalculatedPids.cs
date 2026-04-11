using DotNetObd.Obd;
using DotNetObd.Obd.Models;

namespace DotNetObd.Obd.Pids;

/// <summary>
/// Derived PIDs that compute their values from cached sensor readings rather than querying the ECU.
/// </summary>
public static class CalculatedPids
{
    /// <summary>
    /// Fuel flow rate derived from MAF. Formula: MAF / (AFR x rho_fuel) x 3600. Unit: L/h.
    /// Returns <c>null</c> if MAF is not available.
    /// </summary>
    [ObdPidInfo("FuelFlow", "10")]
    public static readonly CalculatedPid<double> FuelFlowPid = new(
        "FuelFlow",
        "Fuel Flow",
        "L/h",
        PidFormatHint.TwoDecimals,
        sensors =>
        {
            if (!sensors.TryGetValue(StandardPids.MassAirFlow.Pid, out var maf) || maf == null)
                return null;

            const float afr = 14.7f;
            const float fuelDensity = 720;

            return (maf.Value / (afr * fuelDensity)) * 3600.0;
        },
        StandardPids.MassAirFlow.Pid
    );

    /// <summary>
    /// Fuel consumption derived from fuel flow and vehicle speed. Unit: L/100 km.
    /// Returns <c>null</c> if speed is zero or unavailable.
    /// </summary>
    [ObdPidInfo("FuelLPer100Km", "0D", "FuelFlow")]
    public static readonly CalculatedPid<double> FuelPer100KmPid = new(
        "FuelLPer100Km",
        "Liter Per 100Km",
        "L/100km",
        PidFormatHint.OneDecimal,
        sensors =>
        {
            var fuelLh = FuelFlowPid.Decoder(sensors);
            if (fuelLh == null) return null;

            if (!sensors.TryGetValue(StandardPids.VehicleSpeed.Pid, out var speed) || speed == null || speed.Value <= 0)
                return null;

            return (fuelLh.Value / speed.Value) * 100.0;
        },
        StandardPids.VehicleSpeed.Pid,
        FuelFlowPid.Pid
    );
}