using DotNetObd.Elm327;
using DotNetObd.Exceptions;
using DotNetObd.Obd.Interfaces;
using DotNetObd.Obd.Models;
using DotNetObd.Transport;

namespace DotNetObd;

/// <summary>
/// Low-level OBD-II client. Wraps the ELM327 adapter and exposes typed PID queries.
/// For most use cases prefer <see cref="DotNetObd.Services.ObdService"/>.
/// </summary>
public class ObdClient : IDisposable
{
    private readonly Elm327Client _elm;

    /// <param name="transport">The transport layer to communicate with the ELM327 adapter.</param>
    public ObdClient(ITransport transport)
    {
        _elm = new Elm327Client(transport);
    }

    /// <summary>Initialises the ELM327 adapter and opens the transport connection.</summary>
    /// <exception cref="TransportException">Thrown when the connection cannot be opened.</exception>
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

    /// <summary>Sends a raw command string and returns the unparsed response.</summary>
    public async Task<string> QueryRawAsync(string command)
    {
        var response = await _elm.SendCommandAsync(command);
        return string.Join("\n", response.DataLines);
    }

    /// <summary>
    /// Queries a single PID from the ECU and returns its decoded value.
    /// </summary>
    /// <param name="pid">The PID to query.</param>
    /// <param name="printRaw">When <c>true</c>, prints the raw ELM327 response to the console.</param>
    /// <returns>The decoded value, or <c>null</c> if the ECU returned NO DATA.</returns>
    /// <exception cref="PidException">Thrown on decode failure or ECU error.</exception>
    public async Task<object?> QueryPidAsync(IEcuPid pid, bool printRaw = false)
    {
        try
        {
            var response = await _elm.SendCommandAsync(pid.Mode + pid.Pid, printRaw);

            if (response.IsNoData)
            {
                // Console.WriteLine($"Warning: {pid.Name}({pid.Pid}) returned NO DATA");
                return null;
            }

            if (response.IsError)
                throw new Elm327Exception(response.ErrorMessage ?? $"PID  {pid.Name}({pid.Pid}) returned ERROR");

            var bytes = ParseHex(response.DataLines.First());
            if (bytes.Length < 2)
                throw new PidException(pid.Pid, "Invalid ECU response");

            var dataBytes = bytes.Skip(2).ToArray();

            return pid.Decode(dataBytes);
        }
        catch (Elm327Exception ex)
        {
            throw new PidException(pid.Pid, $"Failed to query PID {pid.Name}({pid.Pid})", ex);
        }
        catch (TransportException ex)
        {
            throw new PidException(pid.Pid, $"Transport error while querying PID {pid.Name}({pid.Pid})", ex);
        }
        catch (Exception ex)
        {
            throw new PidException(pid.Pid, $"Unexpected error while querying PID {pid.Name}({pid.Pid})", ex);
        }
    }
    
    /// <summary>
    /// Queries multiple same-mode PIDs in a single ELM327 command and returns their decoded values.
    /// All PIDs must share the same mode byte.
    /// </summary>
    /// <param name="pids">One or more PIDs to query.</param>
    /// <returns>A dictionary mapping each PID to its decoded value (or <c>null</c> if unavailable).</returns>
    /// <exception cref="ArgumentException">Thrown when no PIDs are provided.</exception>
    /// <exception cref="PidException">Thrown on ECU error.</exception>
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

            // Build a lookup so we can match response lines to requested PIDs
            var pidLookup = pids.ToDictionary(p => p.Pid.ToUpperInvariant());

            // ELM327 returns one line per PID (e.g. "41 0C 1A F8", "41 0D 32")
            foreach (var line in response.DataLines)
            {
                var bytes = ParseHex(line);

                // Each line starts with: [mode response byte, pid byte, data bytes...]
                if (bytes.Length < 3)
                    continue;

                var responsePidKey = bytes[1].ToString("X2");

                if (!pidLookup.TryGetValue(responsePidKey, out var matchedPid))
                    continue;

                var dataBytes = bytes.Skip(2).ToArray();

                try
                {
                    results[matchedPid] = matchedPid.Decoder(dataBytes);
                }
                catch
                {
                    results[matchedPid] = null;
                }
            }

            // Fill nulls for any PIDs that had no matching response line
            foreach (var pid in pids)
            {
                if (!results.ContainsKey(pid))
                    results[pid] = null;
            }

            return results;
        }
        catch (Elm327Exception ex)
        {
            throw new PidException(command, "Failed multi-PID query", ex);
        }
    }
    
    /// <inheritdoc/>
    public void Dispose()
    {
        _elm.Dispose();
    }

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