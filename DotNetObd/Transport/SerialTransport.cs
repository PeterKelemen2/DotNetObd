using System.Text;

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
        _port.Open();
        return Task.CompletedTask;
    }

    public Task WriteAsync(string data)
    {
        _port.Write(data + "\r");
        return Task.CompletedTask;
    }

    public async Task<string> ReadAsync(CancellationToken cancellationToken = default)
    {
        return await Task.Run(() =>
        {
            var buffer = new StringBuilder();

            while (true)
            {
                var c = (char)_port.ReadChar();

                if (c == '>')
                    break;

                buffer.Append(c);
            }

            return buffer.ToString();
        }, cancellationToken);
    }

    public void Dispose()
    {
        _port?.Dispose();
    }
}