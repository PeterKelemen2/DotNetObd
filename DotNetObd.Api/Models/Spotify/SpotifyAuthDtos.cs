// ReSharper disable NotAccessedPositionalProperty.Global
// Properties are accessed by System.Text.Json via reflection at serialization time.
namespace DotNetObd.Api.Models.Spotify;

public record SpotifyAuthCallbackResponse(
    string Message,
    bool RefreshTokenReceived,
    string? RefreshToken);

public record SpotifyAuthExchangeResult(
    string AccessToken,
    int ExpiresIn,
    string? RefreshToken);

