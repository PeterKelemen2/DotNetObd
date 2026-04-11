using DotNetObd.Obd.Interfaces;

namespace DotNetObd.Obd.Models;

/// <summary>
/// Represents a PID that derives its value from already-cached sensor readings
/// rather than querying the ECU directly.
/// </summary>
public class CalculatedPid<T> : ICalculatedPid where T : struct
{
    /// <inheritdoc/>
    public string Pid { get; }

    /// <inheritdoc/>
    public string Name { get; }

    /// <inheritdoc/>
    public string Unit { get; }

    /// <inheritdoc/>
    public PidFormatHint FormatHint { get; }

    /// <inheritdoc/>
    public IReadOnlyList<string> DependencyPids { get; }

    /// <summary>Function that computes the value from the current sensor cache.</summary>
    public Func<Dictionary<string, double?>, T?> Decoder { get; }

    /// <param name="pid">Unique PID code used as a cache key.</param>
    /// <param name="name">Human-readable name.</param>
    /// <param name="unit">Display unit for UI rendering.</param>
    /// <param name="formatHint">UI formatting hint.</param>
    /// <param name="decoder">Function that computes the value from the current sensor cache.</param>
    /// <param name="dependencyPids">
    /// PID codes read from the sensor cache by this calculated PID.
    /// Used by the scheduler to cascade trigger promotions to the underlying ECU PIDs.
    /// May include codes of other <see cref="CalculatedPid{T}"/>s; the scheduler resolves transitively.
    /// </param>
    public CalculatedPid(
        string pid,
        string name,
        string unit,
        PidFormatHint formatHint,
        Func<Dictionary<string, double?>, T?> decoder,
        params string[] dependencyPids)
    {
        Pid = pid;
        Name = name;
        Unit = unit;
        FormatHint = formatHint;
        Decoder = decoder;
        DependencyPids = dependencyPids;
    }
}
