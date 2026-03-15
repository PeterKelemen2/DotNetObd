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
