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

    public async Task<T?> QueryPidAsync<T>(ObdPid<T> pid, bool printRaw = false) where T : struct
    {
        try
        {
            var response = await _elm.SendCommandAsync(pid.Mode + pid.Pid, printRaw);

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
    
    
    public async Task<Dictionary<ObdPid<T>, T?>> QueryPidsAsync<T>(params ObdPid<T>[] pids) where T : struct
    {
        if (pids.Length == 0)
            throw new ArgumentException("At least one PID is required");

        // Combine Mode + PID hex codes into a single command
        var command = pids[0].Mode + string.Join("", pids.Select(p => p.Pid));

        try
        {
            var response = await _elm.SendCommandAsync(command);

            // Result dictionary
            var results = new Dictionary<ObdPid<T>, T?>();

            // If the response is NO DATA, mark all as null
            if (response.IsNoData)
            {
                foreach (var pid in pids)
                    results[pid] = null;
                Console.WriteLine($"Warning: Multi-PID query returned NO DATA");
                return results;
            }

            if (response.IsError)
                throw new Elm327Exception(response.ErrorMessage ?? "Multi-PID query error");

            // Parse raw hex
            var bytes = ParseHex(response.DataLines.First());

            int offset = 2; // skip Mode + PID byte for first PID

            foreach (var pid in pids)
            {
                if (bytes.Length < offset + 1)
                {
                    results[pid] = null; // not enough data
                    continue;
                }

                // Extract data bytes for this PID
                int pidLength = 2; // default: 2 bytes, adjust if needed per PID
                var dataBytes = bytes.Skip(offset).Take(pidLength).ToArray();

                try
                {
                    results[pid] = pid.Decoder(dataBytes);
                }
                catch
                {
                    results[pid] = null;
                }

                offset += pidLength;
            }

            return results;
        }
        catch (Elm327Exception ex)
        {
            throw new Exception("Failed multi-PID query", ex);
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