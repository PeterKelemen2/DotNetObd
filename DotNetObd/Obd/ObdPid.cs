namespace DotNetObd.Obd;

public class ObdPid<T>
{
    public string Mode { get; }
    public string Pid { get; }
    public Func<byte[], T> Decoder { get; }

    public ObdPid(string mode, string pid, Func<byte[], T> decoder)
    {
        Mode = mode;
        Pid = pid;
        Decoder = decoder;
    }
}