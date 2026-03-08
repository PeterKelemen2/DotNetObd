using DotNetObd.Obd.Models;

namespace DotNetObd.Obd.Pids;

public static class CalculatedPids
{
    public static readonly CalculatedPid<double> FuelFlowPid = new (
        "FuelFlow",
        "Fuel Flow",
        sensors =>
        {
            if (!sensors.TryGetValue(StandardPids.MassAirFlow.Pid, out var maf) || maf == null)
                return 0.0;

            const float afr = 14.7f;       // stoichiometric air/fuel ratio
            const float fuelDensity = 720; // g/L

            return (maf.Value / (afr * fuelDensity)) * 3600.0; // L/h
        }
    );

    public static readonly CalculatedPid<double> FuelPer100KmPid = new (
        "FuelLPer100Km",
        "Liter Per 100Km",
        sensors =>
        {
            var fuelLh = FuelFlowPid.Decoder(sensors);
            if (fuelLh == null) return null;

            if (!sensors.TryGetValue(StandardPids.VehicleSpeed.Pid, out var speed) || speed == null || speed.Value <= 0)
                return null;

            return (fuelLh.Value / speed.Value) * 100.0;
        }
    );
}