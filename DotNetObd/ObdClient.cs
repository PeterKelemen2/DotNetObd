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

    public async Task<string?> QueryRawAsync(string command)
    {
        var lines = await _elm.SendCommandAsync(command);

        return lines.FirstOrDefault();
    }
}