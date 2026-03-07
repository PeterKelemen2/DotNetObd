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

    public async Task<List<string>> SendCommandAsync(string command)
    {
        await _transport.WriteAsync(command);

        var raw = await _transport.ReadAsync();

        return ParseResponse(command, raw);
    }

    private List<string> ParseResponse(string command, string raw)
    {
        var lines = raw
            .Split('\r', '\n')
            .Select(l => l.Trim())
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Where(l => l != command) // remove echo
            .ToList();

        return lines;
    }
}