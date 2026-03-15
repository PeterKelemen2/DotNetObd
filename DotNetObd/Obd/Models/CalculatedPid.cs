using DotNetObd.Obd.Interfaces;

namespace DotNetObd.Obd.Models;

/// <summary>
/// Represents a PID that derives its value from already-cached sensor readings
/// rather than querying the ECU directly.
/// </summary>
public class CalculatedPid<T> : IObdPid where T : struct
{
    /// <inheritdoc/>
    public string Pid { get; }
    /// <inheritdoc/>
    public string Name { get; }

    /// <summary>Function that computes the value from the current sensor cache.</summary>
    public Func<Dictionary<string, double?>, T?> Decoder { get; }

    /// <param name="pid">Unique PID code used as a cache key.</param>
    /// <param name="name">Human-readable name.</param>
    /// <param name="decoder">Function that computes the value from the current sensor cache.</param>
    public CalculatedPid(string pid, string name, Func<Dictionary<string, double?>, T?> decoder)
    {
        Pid = pid;
        Name = name;
        Decoder = decoder;
    }
}