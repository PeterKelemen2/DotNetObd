using System.Text;
using DotNetObd.Exceptions;

namespace DotNetObd.Transport;

using System.IO.Ports;

/// <summary>
/// <see cref="ITransport"/> implementation backed by a serial port (RS-232 or Bluetooth SPP via rfcomm).
/// </summary>
public class SerialTransport : ITransport
{
    private readonly SerialPort _port;

    /// <param name="portName">Serial port name, e.g. <c>/dev/rfcomm0</c> or <c>COM3</c>.</param>
    /// <param name="baudRate">Baud rate. Most ELM327 adapters default to 38400 or 115200.</param>
    public SerialTransport(string portName, int baudRate = 38400)
    {
        _port = new SerialPort(portName, baudRate);
        _port.NewLine = "\r";
    }

    /// <inheritdoc/>
    public Task ConnectAsync()
    {
        try
        {
            _port.Open();
            _port.DiscardInBuffer();
            _port.DiscardOutBuffer();
            return Task.CompletedTask;
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new TransportException($"Access denied to port {_port.PortName}", ex);
        }
        catch (IOException ex)
        {
            throw new TransportException($"I/O error while opening port {_port.PortName}", ex);
        }
        catch (Exception ex)
        {
            throw new TransportException($"Failed to open serial port {_port.PortName}", ex);
        }
    }

    /// <inheritdoc/>
    public Task WriteAsync(string data)
    {
        try
        {
            _port.Write(data + "\r");
            return Task.CompletedTask;
        }
        catch (InvalidOperationException ex)
        {
            throw new TransportException("Port is not open", ex);
        }
        catch (IOException ex)
        {
            throw new TransportException("I/O error while writing to port", ex);
        }
    }

    /// <inheritdoc/>
    public async Task<string> ReadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await Task.Run(() =>
            {
                var buffer = new StringBuilder();

                while (true)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var c = (char)_port.ReadChar();

                    if (c == '>')
                        break;

                    buffer.Append(c);
                }

                return buffer.ToString();
            }, cancellationToken);
        }
        catch (TimeoutException ex)
        {
            throw new TransportException("Timeout while reading from port", ex);
        }
        catch (IOException ex)
        {
            throw new TransportException("I/O error while reading from port", ex);
        }
        catch (Exception ex)
        {
            throw new TransportException("Unexpected error while reading from port", ex);
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _port?.Dispose();
    }
}