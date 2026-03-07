using DotNetObd.Transport;

namespace DotNetObd.Elm327;

public class Elm327Client
{
    private readonly ITransport _transport;

    public Elm327Client(ITransport transport)
    {
        _transport = transport;
    }

    public async Task InitializeAsync()
    {
        await _transport.ConnectAsync();

        await SendCommandAsync("ATZ");
        await SendCommandAsync("ATE0");
        await SendCommandAsync("ATL0");
        await SendCommandAsync("ATS0");
        await SendCommandAsync("ATH0");
        await SendCommandAsync("ATSP0");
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