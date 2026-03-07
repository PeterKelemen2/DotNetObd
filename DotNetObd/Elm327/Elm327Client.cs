using DotNetObd.Transport;

namespace DotNetObd.Elm327;

public class Elm327Client
{
    private readonly ITransport _transport;

    private static readonly string[] InitCommands =
    [
        "ATZ",
        "ATE0",
        "ATL0",
        "ATS0",
        "ATH0",
        "ATSP0"
    ];

    public Elm327Client(ITransport transport)
    {
        _transport = transport;
    }

    public async Task InitializeAsync()
    {
        await _transport.ConnectAsync();

        foreach (var command in InitCommands)
        {
            await SendCommandAsync(command);
        }
    }

    public async Task<Elm327Response> SendCommandAsync(string command)
    {
        await _transport.WriteAsync(command);

        var raw = await _transport.ReadAsync();

        return Elm327Parser.Parse(command, raw);
    }
}