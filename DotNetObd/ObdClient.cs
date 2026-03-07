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

    public async Task<T?> QueryPidAsync<T>(ObdPid<T> pid) where T : struct
    {
        try
        {
            var response = await _elm.SendCommandAsync(pid.Mode + pid.Pid);

            if (response.IsNoData)
            {
                // Skip this cycle instead of throwing
                Console.WriteLine($"Warning: PID {pid.Pid} returned NO DATA");
                return null;
            }

            if (response.IsError)
                throw new Elm327Exception(response.ErrorMessage ?? $"PID {pid.Pid} returned ERROR");

            var bytes = ParseHex(response.DataLines.First());

            if (bytes.Length < 2)
                throw new PidException(pid.Pid, "Invalid ECU response");

            var dataBytes = bytes.Skip(2).ToArray();

            return pid.Decoder(dataBytes);
        }
        catch (Elm327Exception ex)
        {
            throw new PidException(pid.Pid, $"Failed to query PID {pid.Pid}", ex);
        }
        catch (TransportException ex)
        {
            throw new PidException(pid.Pid, $"Transport error while querying PID {pid.Pid}", ex);
        }
        catch (Exception ex)
        {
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