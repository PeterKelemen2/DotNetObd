using DotNetObd.Obd.Models;

namespace DotNetObd.Obd.Interfaces;

/// <summary>
/// Base interface for all OBD-II PIDs (both ECU-queried and calculated).
/// </summary>
public interface IObdPid
{
    /// <summary>The PID code (e.g. "0C" for Engine RPM).</summary>
    string Pid { get; }

    /// <summary>Human-readable name of the PID.</summary>
    string Name { get; }

    /// <summary>Display unit for UI rendering (e.g. km/h, rpm, %).</summary>
    string Unit { get; }

    /// <summary>Formatting hint for UI rendering.</summary>
    PidFormatHint FormatHint { get; }
}

/// <summary>
/// Represents a PID that communicates with the ECU and decodes raw bytes.
/// </summary>
public interface IEcuPid : IObdPid
{
    /// <summary>OBD-II mode byte (e.g. "01" for current data).</summary>
    string Mode { get; }

    /// <summary>Decodes raw ECU response bytes into a value.</summary>
    object Decode(byte[] bytes);
}

/// <summary>
/// Represents a PID whose value is derived from the sensor cache rather than the ECU.
/// Exposes dependency PID codes so the scheduler can cascade promotion to the underlying ECU PIDs.
/// </summary>
public interface ICalculatedPid : IObdPid
{
    /// <summary>
    /// PID codes this calculated PID reads from the sensor cache.
    /// May include codes of other <see cref="ICalculatedPid"/>s; the scheduler resolves transitively.
    /// </summary>
    IReadOnlyList<string> DependencyPids { get; }
}
