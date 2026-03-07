namespace DotNetObd.Transport;

public interface ITransport : IDisposable
{
    Task ConnectAsync();
    Task WriteAsync(string data);
    Task<string> ReadAsync(CancellationToken cancellationToken = default);
}