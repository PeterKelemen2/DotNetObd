using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using DotNetObd.Api.Configuration.Spotify;
using DotNetObd.Api.Models.Spotify;
using Microsoft.Extensions.Options;

namespace DotNetObd.Api.Services.Spotify;

public class SpotifyTokenService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly SpotifyOptions _options;
    private readonly ILogger<SpotifyTokenService> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);

    private string? _refreshToken;
    private string? _accessToken;
    private DateTimeOffset _expiresAt = DateTimeOffset.MinValue;

    public SpotifyTokenService(
        IHttpClientFactory httpClientFactory,
        IOptions<SpotifyOptions> options,
        ILogger<SpotifyTokenService> logger)
    {
        _httpClientFactory = httpClientFactory;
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

        var client = _httpClientFactory.CreateClient("SpotifyAuth");

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/token");
        request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["redirect_uri"] = redirectUri
        });

        var basic = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_options.ClientId}:{_options.ClientSecret}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", basic);

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, cancellationToken);
        }
        catch (Exception ex)
        {
            throw new SpotifyServiceException(SpotifyFailureKind.Upstream, "Failed to reach Spotify accounts service.", ex);
        }

        var payload = await response.Content.ReadAsStringAsync(cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized || response.StatusCode == HttpStatusCode.BadRequest)
        {
            _logger.LogWarning("Spotify authorization-code exchange rejected: {StatusCode} {Payload}",
                (int)response.StatusCode, payload);
            throw new SpotifyServiceException(SpotifyFailureKind.Unauthorized, "Spotify authorization code is invalid or expired.");
        }

        if (!response.IsSuccessStatusCode)
            throw new SpotifyServiceException(SpotifyFailureKind.Upstream, "Spotify token exchange failed due to upstream service error.");

        using var doc = JsonDocument.Parse(payload);
        if (!doc.RootElement.TryGetProperty("access_token", out var tokenElement))
            throw new SpotifyServiceException(SpotifyFailureKind.Upstream, "Spotify token response did not include access_token.");

        var accessToken = tokenElement.GetString();
        if (string.IsNullOrWhiteSpace(accessToken))
            throw new SpotifyServiceException(SpotifyFailureKind.Upstream, "Spotify token response included an empty access token.");

        var expiresIn = doc.RootElement.TryGetProperty("expires_in", out var expiresInElement)
            ? expiresInElement.GetInt32()
            : 3600;

        var refreshToken = doc.RootElement.TryGetProperty("refresh_token", out var refreshTokenElement)
            ? refreshTokenElement.GetString()
            : null;

        _accessToken = accessToken;
        _expiresAt = DateTimeOffset.UtcNow.AddSeconds(Math.Max(expiresIn, 60));

        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            _refreshToken = refreshToken;
            _options.RefreshToken = refreshToken;
        }

        return new SpotifyAuthExchangeResult(accessToken, expiresIn, refreshToken);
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
        var client = _httpClientFactory.CreateClient("SpotifyAuth");

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/token");
        request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["refresh_token"] = _refreshToken!
        });

        var basic = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_options.ClientId}:{_options.ClientSecret}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", basic);

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, cancellationToken);
        }
        catch (Exception ex)
        {
            throw new SpotifyServiceException(
                SpotifyFailureKind.Upstream,
                "Failed to reach Spotify accounts service.",
                ex);
        }

        var payload = await response.Content.ReadAsStringAsync(cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized || response.StatusCode == HttpStatusCode.BadRequest)
        {
            _logger.LogWarning("Spotify token refresh rejected: {StatusCode} {Payload}", (int)response.StatusCode, payload);
            throw new SpotifyServiceException(SpotifyFailureKind.Unauthorized, "Spotify credentials are invalid or expired.");
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new SpotifyServiceException(
                SpotifyFailureKind.Upstream,
                "Spotify token refresh failed due to upstream service error.");
        }

        using var doc = JsonDocument.Parse(payload);
        if (!doc.RootElement.TryGetProperty("access_token", out var tokenElement))
            throw new SpotifyServiceException(SpotifyFailureKind.Upstream, "Spotify token response did not include access_token.");

        var token = tokenElement.GetString();
        var expiresIn = doc.RootElement.TryGetProperty("expires_in", out var expiresInElement)
            ? expiresInElement.GetInt32()
            : 3600;

        if (string.IsNullOrWhiteSpace(token))
            throw new SpotifyServiceException(SpotifyFailureKind.Upstream, "Spotify token response included an empty access token.");

        _accessToken = token;
        _expiresAt = DateTimeOffset.UtcNow.AddSeconds(Math.Max(expiresIn, 60));

        if (doc.RootElement.TryGetProperty("refresh_token", out var refreshTokenElement))
        {
            var refreshed = refreshTokenElement.GetString();
            if (!string.IsNullOrWhiteSpace(refreshed))
            {
                _refreshToken = refreshed;
                _options.RefreshToken = refreshed;
            }
        }
    }
}

