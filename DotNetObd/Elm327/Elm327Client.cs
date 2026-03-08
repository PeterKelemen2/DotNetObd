using DotNetObd.Exceptions;
using DotNetObd.Transport;

namespace DotNetObd.Elm327;

public class Elm327Client
{
    private readonly ITransport _transport;

    private static readonly string[] InitCommands =
    [
        "ATZ",    // Reset ELM327 adapter to default state
        "ATE0",   // Echo off – commands sent to ELM327 are not echoed back
        "ATL0",   // Linefeeds off – responses won’t include linefeed characters
        "ATS0",   // Spaces off – remove extra spaces in response for faster parsing
        "ATH0",   // Headers off – suppress protocol headers in responses
        "ATSP0",  // Auto protocol – automatically detect the car’s OBD protocol
        "ATAT0",  // Adaptive timing off – disables ELM’s automatic delay between commands
        "ATST0A"  // Timeout setting – sets ECU response timeout to 0x0A (10*4ms = 40ms)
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
            
            if (printRaw) Console.WriteLine($"RAW: [{raw.Replace("\r","\\r").Replace("\n","\\n")}]");

            var response = Elm327Parser.Parse(command, raw);

            if (response.IsError)
                throw new Elm327Exception($"ELM327 returned error for command {command}: {response.ErrorMessage}");

            // Instead of throwing, just log and return
            if (response.IsNoData)
            {
                // Console.WriteLine($"Warning: PID {command} returned NO DATA");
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