using DotNetObd.Obd.Interfaces;

namespace DotNetObd.Obd.Models;

public class ObdPid<T> : IObdPid
{
    public string Mode { get; }
    public string Pid { get; }
    public string Name { get; }
    public Func<byte[], T> Decoder { get; }

    public ObdPid(string mode, string pid, string name ,Func<byte[], T> decoder)
    {
        Mode = mode;
        Pid = pid;
        Name = name;
        Decoder = decoder;
    }
    
    public object Decode(byte[] bytes) => Decoder(bytes)!;
}