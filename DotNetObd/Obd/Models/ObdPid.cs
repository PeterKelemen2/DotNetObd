using DotNetObd.Obd.Interfaces;

namespace DotNetObd.Obd.Models;

/// <summary>Represents an ECU-queried OBD-II PID with a typed decoder.</summary>
public class ObdPid<T> : IEcuPid
{
    /// <inheritdoc/>
    public string Mode { get; }

    /// <inheritdoc/>
    public string Pid { get; }

    /// <inheritdoc/>
    public string Name { get; }

    /// <inheritdoc/>
    public string Unit { get; }

    /// <inheritdoc/>
    public PidFormatHint FormatHint { get; }

    /// <summary>Typed decoder function applied to the raw ECU response bytes.</summary>
    public Func<byte[], T> Decoder { get; }

    /// <param name="mode">OBD-II mode byte (e.g. "01").</param>
    /// <param name="pid">PID code (e.g. "0C").</param>
    /// <param name="name">Human-readable name.</param>
    /// <param name="unit">Display unit for UI rendering.</param>
    /// <param name="formatHint">UI formatting hint.</param>
    /// <param name="decoder">Function to decode raw ECU bytes into a value.</param>
    public ObdPid(
        string mode,
        string pid,
        string name,
        string unit,
        PidFormatHint formatHint,
        Func<byte[], T> decoder)
    {
        Mode = mode;
        Pid = pid;
        Name = name;
        Unit = unit;
        FormatHint = formatHint;
        Decoder = decoder;
    }

    /// <inheritdoc/>
    public object Decode(byte[] bytes) => Decoder(bytes)!;
}