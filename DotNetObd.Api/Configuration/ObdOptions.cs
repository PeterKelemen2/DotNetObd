namespace DotNetObd.Api.Configuration;

public class ObdOptions
{
    public const string SectionName = "Obd";

    public string SerialPort { get; set; } = "/dev/rfcomm1";
    public int BaudRate { get; set; } = 115200;
}

