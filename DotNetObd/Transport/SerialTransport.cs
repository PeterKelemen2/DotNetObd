using System.Text;
using DotNetObd.Exceptions;

namespace DotNetObd.Transport;

using System.IO.Ports;

public class SerialTransport : ITransport
{
    private readonly SerialPort _port;

    public SerialTransport(string portName, int baudRate = 38400)
    {
        _port = new SerialPort(portName, baudRate);
        _port.NewLine = "\r";
    }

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

    public void Dispose()
    {
        _port?.Dispose();
    }
}