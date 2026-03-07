namespace DotNetObd.Obd;

public class ObdResponse
{
    public string Raw { get; }

    public ObdResponse(string raw)
    {
        Raw = raw;
    }

    public byte[] GetDataBytes()
    {
        var hex = Raw.Replace(" ", "");

        var bytes = new byte[hex.Length / 2];

        for (int i = 0; i < bytes.Length; i++)
        {
            bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
        }

        return bytes;
    }
}