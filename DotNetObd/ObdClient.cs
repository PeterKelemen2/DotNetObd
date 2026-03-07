using DotNetObd.Elm327;
using DotNetObd.Exceptions;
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

    public async Task ConnectAsync()
    {
        try
        {
            await _elm.InitializeAsync();
        }
        catch (Elm327Exception)
        {
            throw; // already specific, propagate
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            throw new TransportException("Failed to connect to transport.", ex);
        }
    }

    public async Task<Elm327Response?> QueryRawAsync(string command)
    {
        var response = await _elm.SendCommandAsync(command);

        return response;
    }

    public async Task<T> QueryPidAsync<T>(ObdPid<T> pid)
    {
        try
        {
            // Send command via ELM327 client
            var response = await _elm.SendCommandAsync(pid.Mode + pid.Pid);

            // Handle ELM327-level errors
            if (response.IsNoData)
                throw new Elm327Exception($"PID {pid.Pid} returned NO DATA");

            if (response.IsError)
                throw new Elm327Exception(response.ErrorMessage ?? $"PID {pid.Pid} returned ERROR");

            // Decode the raw hex data
            var bytes = ParseHex(response.DataLines.First());
            
            if (bytes.Length < 2)
                throw new PidException(pid.Pid, "Invalid ECU response");

            var dataBytes = bytes.Skip(2).ToArray();
            
            // Apply the PID's decoder lambda
            return pid.Decoder(dataBytes);
        }
        catch (Elm327Exception ex)
        {
            // Wrap in a PID-level exception for higher-level consumers
            throw new PidException(pid.Pid, $"Failed to query PID {pid.Pid}", ex);
        }
        catch (TransportException ex)
        {
            // Transport errors bubble up as PID exceptions too
            throw new PidException(pid.Pid, $"Transport error while querying PID {pid.Pid}", ex);
        }
        catch (Exception ex)
        {
            // Any other errors in decoding
            throw new PidException(pid.Pid, $"Unexpected error while querying PID {pid.Pid}", ex);
        }
    }

    // private static byte[] ParseHex(string hex)
    // {
    //     hex = hex.Replace(" ", "");
    //     var bytes = new byte[hex.Length / 2];
    //
    //     for (int i = 0; i < bytes.Length; i++)
    //     {
    //         bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
    //     }
    //
    //     return bytes;
    // }
    
    private static byte[] ParseHex(string hex)
    {
        hex = hex.Replace(" ", "").Trim();

        if (hex.Length % 2 != 0)
            throw new FormatException($"Invalid hex length: {hex}");

        var bytes = new byte[hex.Length / 2];

        for (int i = 0; i < bytes.Length; i++)
        {
            bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
        }

        return bytes;
    }
}