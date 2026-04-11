namespace DotNetObd.Api.Configuration;

public class SimulationOptions
{
    public const string SectionName = "Simulation";

    public bool TestModeEnabled { get; set; }
    public double DefaultMinValue { get; set; } = 0;
    public double DefaultMaxValue { get; set; } = 100;

    /// <summary>
    /// Optional program-level range overrides keyed by PID code.
    /// Used when simulation.json does not explicitly define a PID.
    /// </summary>
    public List<SimulationPidOptions> Pids { get; set; } = [];
}

public class SimulationPidOptions
{
    public string PidCode { get; set; } = "";
    public double Min { get; set; }
    public double Max { get; set; } = 100;
}
