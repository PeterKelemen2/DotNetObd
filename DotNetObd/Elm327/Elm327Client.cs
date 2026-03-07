using DotNetObd.Exceptions;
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

        await Task.Delay(500); // allow bluetooth serial to stabilize

        foreach (var command in InitCommands)
        {
            await SendCommandAsync(command, printRaw:true);

            if (command == "ATZ")
                await Task.Delay(1000);
        }
    }
    
    public async Task<Elm327Response> SendCommandAsync(string command, bool printRaw = false)
    {
        try
        {
            await _transport.WriteAsync(command);

            var raw = await _transport.ReadAsync();

            if (printRaw)
            {
                Console.WriteLine($"RAW: [{raw.Replace("\r","\\r").Replace("\n","\\n")}]");
            }

            var response = Elm327Parser.Parse(command, raw);

            if (response.IsError)
                throw new Elm327Exception($"ELM327 returned error for command {command}: {response.ErrorMessage}");

            // Instead of throwing, just log and return
            if (response.IsNoData)
            {
                Console.WriteLine($"Warning: PID {command} returned NO DATA");
                return response; // caller can check IsNoData
            }

            return response;
        }
        catch (TimeoutException ex)
        {
            throw new TransportException("Timeout while waiting for response.", ex);
        }
        catch (IOException ex)
        {
            throw new TransportException("Transport I/O error.", ex);
        }
    }
}