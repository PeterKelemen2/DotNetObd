using DotNetObd.Elm327;
using DotNetObd.Obd;
using DotNetObd.Transport;

namespace DotNetObd;

public class ObdClient
{
    private readonly Elm327Client _elm;

    public ObdClient(ITransport transport)
    {
        _elm = new Elm327Client(transport);
    }

    public Task ConnectAsync()
    {
        return _elm.InitializeAsync();
    }

    public async Task<Elm327Response?> QueryRawAsync(string command)
    {
        var response = await _elm.SendCommandAsync(command);

        return response;
    }

    public async Task<T> QueryPidAsync<T>(ObdPid<T> pid)
    {
        var response = await _elm.SendCommandAsync(pid.Mode + pid.Pid);

        if (response.IsNoData)
            throw new InvalidOperationException($"PID {pid.Pid} returned NO DATA");

        if (response.IsError)
            throw new InvalidOperationException(response.ErrorMessage ?? "Unknown error");

        var bytes = ParseHex(response.DataLines.First());
        return pid.Decoder(bytes);
    }

    private static byte[] ParseHex(string hex)
    {
        hex = hex.Replace(" ", "");
        var bytes = new byte[hex.Length / 2];

        for (int i = 0; i < bytes.Length; i++)
        {
            bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
        }

        return bytes;
    }
}