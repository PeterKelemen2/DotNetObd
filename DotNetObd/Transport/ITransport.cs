namespace DotNetObd.Transport;

/// <summary>
/// Abstraction over the physical link to the ELM327 adapter (e.g. serial port, Bluetooth SPP).
/// Implement this interface to add support for new transport types.
/// </summary>
public interface ITransport : IDisposable
{
    /// <summary>Opens the connection to the adapter.</summary>
    /// <exception cref="DotNetObd.Exceptions.TransportException">Thrown on connection failure.</exception>
    Task ConnectAsync();

    /// <summary>Sends a command string to the adapter.</summary>
    /// <param name="data">The raw command text (without line terminator).</param>
    Task WriteAsync(string data);

    /// <summary>Reads the adapter's response, blocking until the ELM327 prompt character is received.</summary>
    /// <param name="cancellationToken">Token to cancel the read operation.</param>
    Task<string> ReadAsync(CancellationToken cancellationToken = default);
}