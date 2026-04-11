namespace DotNetObd.Api.Models;

public class SimulationDocument
{
    /// <summary>Fallback phases used for any PID without an explicit entry.</summary>
    public List<SimPhase> DefaultPhases { get; set; } =
    [
        new SimPhase { Direction = SimDirection.Up, Ticks = 4 },
        new SimPhase { Direction = SimDirection.Flat, Ticks = 3 },
        new SimPhase { Direction = SimDirection.Down, Ticks = 4 },
    ];

    /// <summary>
    /// Per-PID simulation configuration. PIDs not listed use DefaultPhases and
    /// min/max defaults from SimulationOptions in appsettings.
    /// </summary>
    public List<SimPidConfig> Pids { get; set; } = [];
}

public class SimPidConfig
{
    public string PidCode { get; set; } = "";
    public double Min { get; set; } = 0;
    public double Max { get; set; } = 100;

    /// <summary>If null, the document's <see cref="SimulationDocument.DefaultPhases"/> are used.</summary>
    public List<SimPhase>? Phases { get; set; }
}

public class SimPhase
{
    public SimDirection Direction { get; set; }
    public int Ticks { get; set; }
}

public enum SimDirection { Up, Flat, Down }
