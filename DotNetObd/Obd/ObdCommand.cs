namespace DotNetObd.Obd;

public class ObdCommand
{
    public string Mode { get; }
    public string Pid { get; }

    public ObdCommand(string mode, string pid)
    {
        Mode = mode;
        Pid = pid;
    }

    public string ToCommandString()
    {
        return Mode + Pid;
    }
}