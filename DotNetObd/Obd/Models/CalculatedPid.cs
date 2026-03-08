using DotNetObd.Exceptions;
using DotNetObd.Obd.Interfaces;

namespace DotNetObd.Obd.Models;

/// <summary>
/// Represents a PID that calculates its value from existing sensor results,
/// rather than querying the ECU.
/// </summary>

public class CalculatedPid<T> : IObdPid where T : struct
{
    public string Mode => throw new NotSupportedException("Calculated PIDs do not have a mode.");
    public string Pid { get; }
    public string Name { get; }
    public object Decode(byte[] bytes) => throw new NotSupportedException("Calculated PIDs cannot decode bytes.");

    public Func<Dictionary<string, double?>, T?> Decoder { get; }

    public CalculatedPid(string pid,string name , Func<Dictionary<string, double?>, T?> decoder)
    {
        Pid = pid;
        Name = name;
        Decoder = decoder;
    }
}