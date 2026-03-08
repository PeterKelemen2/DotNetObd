namespace DotNetObd.Obd;

public interface IObdPid
{
    string Mode { get; }
    string Pid { get; }
    object Decode(byte[] bytes); // returns object for storage
}