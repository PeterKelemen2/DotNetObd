namespace DotNetObd.Obd.Interfaces;

/// <summary>
/// Represents a PID that communicates with the ECU and decodes bytes.
/// </summary>
public interface IObdPid
{
    string Mode { get; }
    string Pid { get; }
    string Name { get; }
    object Decode(byte[] bytes); // returns object for storage
}
