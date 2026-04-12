namespace DotNetObd.Api.Services.Spotify;

public enum SpotifyFailureKind
{
    Unauthorized,
    Forbidden,
    NoActiveDevice,
    Upstream,
    BadRequest,
    NetworkError
}

public class SpotifyServiceException : Exception
{
    public SpotifyServiceException(SpotifyFailureKind kind, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        Kind = kind;
    }

    public SpotifyFailureKind Kind { get; }
}

