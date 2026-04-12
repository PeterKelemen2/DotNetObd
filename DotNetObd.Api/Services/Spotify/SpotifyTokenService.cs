using DotNetObd.Api.Configuration.Spotify;
using DotNetObd.Api.Models.Spotify;
using Microsoft.Extensions.Options;
using SpotifyAPI.Web;

namespace DotNetObd.Api.Services.Spotify;

public class SpotifyTokenService
{
    private readonly SpotifyOptions _options;
    private readonly ILogger<SpotifyTokenService> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly OAuthClient _oauth = new();

    private string? _refreshToken;
    private string? _accessToken;
    private DateTimeOffset _expiresAt = DateTimeOffset.MinValue;

    // Client-credentials token (used for public content not owned by the user)
    private readonly SemaphoreSlim _ccGate = new(1, 1);
    private string? _ccAccessToken;
    private DateTimeOffset _ccExpiresAt = DateTimeOffset.MinValue;

    public SpotifyTokenService(
        IOptions<SpotifyOptions> options,
        ILogger<SpotifyTokenService> logger)
    {
        _options = options.Value;
        _logger = logger;
        _refreshToken = _options.RefreshToken;
    }

    public bool HasRefreshToken => !string.IsNullOrWhiteSpace(_refreshToken);

    public async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        EnsureConfigured();

        if (!string.IsNullOrWhiteSpace(_accessToken) && _expiresAt > DateTimeOffset.UtcNow.AddSeconds(30))
            return _accessToken;

        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (!string.IsNullOrWhiteSpace(_accessToken) && _expiresAt > DateTimeOffset.UtcNow.AddSeconds(30))
                return _accessToken;

            await RefreshTokenAsync(cancellationToken);
            return _accessToken!;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<SpotifyAuthExchangeResult> ExchangeAuthorizationCodeAsync(
        string code,
        string redirectUri,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.ClientId) || string.IsNullOrWhiteSpace(_options.ClientSecret))
        {
            throw new SpotifyServiceException(
                SpotifyFailureKind.Unauthorized,
                "Spotify credentials are not configured. Set Spotify:ClientId and Spotify:ClientSecret.");
        }

        try
        {
            var tokenResponse = await _oauth.RequestToken(
                new AuthorizationCodeTokenRequest(_options.ClientId, _options.ClientSecret, code, new Uri(redirectUri)),
                cancellationToken);

            _accessToken = tokenResponse.AccessToken;
            _expiresAt = DateTimeOffset.UtcNow.AddSeconds(Math.Max(tokenResponse.ExpiresIn, 60));

            if (!string.IsNullOrWhiteSpace(tokenResponse.RefreshToken))
            {
                _refreshToken = tokenResponse.RefreshToken;
                _options.RefreshToken = tokenResponse.RefreshToken;
            }

            return new SpotifyAuthExchangeResult(
                tokenResponse.AccessToken,
                tokenResponse.ExpiresIn,
                tokenResponse.RefreshToken);
        }
        catch (APIUnauthorizedException ex)
        {
            _logger.LogWarning(ex, "Spotify authorization-code exchange rejected.");
            throw new SpotifyServiceException(SpotifyFailureKind.Unauthorized, "Spotify authorization code is invalid or expired.", ex);
        }
        catch (APIException ex)
        {
            throw new SpotifyServiceException(SpotifyFailureKind.Upstream, "Spotify token exchange failed due to upstream service error.", ex);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Spotify authorization-code exchange failed due to network connectivity.");
            throw new SpotifyServiceException(SpotifyFailureKind.NetworkError, "Could not reach Spotify accounts service.", ex);
        }
    }

    public async Task<string> GetClientCredentialsTokenAsync(CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(_ccAccessToken) && _ccExpiresAt > DateTimeOffset.UtcNow.AddSeconds(30))
            return _ccAccessToken;

        await _ccGate.WaitAsync(cancellationToken);
        try
        {
            if (!string.IsNullOrWhiteSpace(_ccAccessToken) && _ccExpiresAt > DateTimeOffset.UtcNow.AddSeconds(30))
                return _ccAccessToken;

            await RefreshClientCredentialsAsync(cancellationToken);
            return _ccAccessToken!;
        }
        finally
        {
            _ccGate.Release();
        }
    }

    private void EnsureConfigured()
    {
        if (string.IsNullOrWhiteSpace(_options.ClientId) ||
            string.IsNullOrWhiteSpace(_options.ClientSecret) ||
            string.IsNullOrWhiteSpace(_refreshToken))
        {
            throw new SpotifyServiceException(
                SpotifyFailureKind.Unauthorized,
                "Spotify credentials are not configured. Set Spotify:ClientId, Spotify:ClientSecret, and Spotify:RefreshToken.");
        }
    }

    private async Task RefreshTokenAsync(CancellationToken cancellationToken)
    {
        try
        {
            var tokenResponse = await _oauth.RequestToken(
                new AuthorizationCodeRefreshRequest(_options.ClientId, _options.ClientSecret, _refreshToken!),
                cancellationToken);

            _accessToken = tokenResponse.AccessToken;
            _expiresAt = DateTimeOffset.UtcNow.AddSeconds(Math.Max(tokenResponse.ExpiresIn, 60));

            if (!string.IsNullOrWhiteSpace(tokenResponse.RefreshToken))
            {
                _refreshToken = tokenResponse.RefreshToken;
                _options.RefreshToken = tokenResponse.RefreshToken;
            }
        }
        catch (APIUnauthorizedException ex)
        {
            _logger.LogWarning(ex, "Spotify token refresh rejected.");
            throw new SpotifyServiceException(SpotifyFailureKind.Unauthorized, "Spotify credentials are invalid or expired.", ex);
        }
        catch (APIException ex)
        {
            throw new SpotifyServiceException(SpotifyFailureKind.Upstream, "Spotify token refresh failed due to upstream service error.", ex);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Spotify token refresh failed due to network connectivity.");
            throw new SpotifyServiceException(SpotifyFailureKind.NetworkError, "Could not reach Spotify accounts service.", ex);
        }
    }

    private async Task RefreshClientCredentialsAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.ClientId) || string.IsNullOrWhiteSpace(_options.ClientSecret))
        {
            throw new SpotifyServiceException(
                SpotifyFailureKind.Unauthorized,
                "Spotify credentials are not configured. Set Spotify:ClientId and Spotify:ClientSecret.");
        }

        try
        {
            var tokenResponse = await _oauth.RequestToken(
                new ClientCredentialsRequest(_options.ClientId, _options.ClientSecret),
                cancellationToken);

            _ccAccessToken = tokenResponse.AccessToken;
            _ccExpiresAt = DateTimeOffset.UtcNow.AddSeconds(Math.Max(tokenResponse.ExpiresIn, 60));
        }
        catch (APIUnauthorizedException ex)
        {
            _logger.LogWarning(ex, "Spotify client credentials request rejected.");
            throw new SpotifyServiceException(SpotifyFailureKind.Unauthorized, "Spotify client credentials are invalid.", ex);
        }
        catch (APIException ex)
        {
            throw new SpotifyServiceException(SpotifyFailureKind.Upstream, "Spotify client credentials token request failed.", ex);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Spotify client credentials token request failed due to network connectivity.");
            throw new SpotifyServiceException(SpotifyFailureKind.NetworkError, "Could not reach Spotify accounts service.", ex);
        }
    }
}

