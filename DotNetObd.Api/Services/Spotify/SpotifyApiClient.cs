using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using DotNetObd.Api.Configuration.Spotify;
using DotNetObd.Api.Models.Spotify;
using Microsoft.Extensions.Options;

namespace DotNetObd.Api.Services.Spotify;

public class SpotifyApiClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly SpotifyTokenService _tokenService;
    private readonly SpotifyOptions _options;

    public SpotifyApiClient(
        IHttpClientFactory httpClientFactory,
        SpotifyTokenService tokenService,
        IOptions<SpotifyOptions> options)
    {
        _httpClientFactory = httpClientFactory;
        _tokenService = tokenService;
        _options = options.Value;
    }

    public async Task<SpotifyPagedResponse<SpotifyPlaylistSummaryDto>> GetPlaylistsAsync(
        int limit,
        int offset,
        CancellationToken cancellationToken)
    {
        using var response = await SendAsync(
            HttpMethod.Get,
            $"/v1/me/playlists?limit={limit}&offset={offset}",
            cancellationToken);
        var payload = await response.Content.ReadAsStringAsync(cancellationToken);
        return SpotifyPayloadMapper.MapPlaylists(payload);
    }

    public async Task<SpotifyPagedResponse<SpotifyPlaylistTrackDto>> GetPlaylistTracksAsync(
        string playlistId,
        int limit,
        int offset,
        CancellationToken cancellationToken)
    {
        var market = string.IsNullOrWhiteSpace(_options.Market) ? "from_token" : _options.Market;
        using var response = await SendAsync(
            HttpMethod.Get,
            $"/v1/playlists/{Uri.EscapeDataString(playlistId)}?limit={limit}&offset={offset}&market={Uri.EscapeDataString(market)}",
            cancellationToken);

        var payload = await response.Content.ReadAsStringAsync(cancellationToken);

        return SpotifyPayloadMapper.MapPlaylistTracks(payload);
    }

    public async Task<SpotifyCurrentPlaybackDto> GetCurrentPlaybackAsync(CancellationToken cancellationToken)
    {
        var market = string.IsNullOrWhiteSpace(_options.Market) ? "from_token" : _options.Market;
        using var response = await SendAsync(
            HttpMethod.Get,
            $"/v1/me/player?market={Uri.EscapeDataString(market)}",
            cancellationToken);

        if (response.StatusCode == HttpStatusCode.NoContent)
            return new SpotifyCurrentPlaybackDto(false, null, null, null, [], null, 0, 0);

        var payload = await response.Content.ReadAsStringAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(payload))
            return new SpotifyCurrentPlaybackDto(false, null, null, null, [], null, 0, 0);

        return SpotifyPayloadMapper.MapCurrentPlayback(payload);
    }

    public Task SkipNextAsync(string? deviceId, CancellationToken cancellationToken)
        => ExecutePlayerCommandAsync(HttpMethod.Post, "/v1/me/player/next", deviceId, cancellationToken);

    public Task SkipPreviousAsync(string? deviceId, CancellationToken cancellationToken)
        => ExecutePlayerCommandAsync(HttpMethod.Post, "/v1/me/player/previous", deviceId, cancellationToken);

    public Task PlayAsync(SpotifyPlayRequest? request, CancellationToken cancellationToken)
    {
        var body = BuildPlayBody(request);
        return ExecutePlayerCommandAsync(HttpMethod.Put, "/v1/me/player/play", request?.DeviceId, cancellationToken, content: body);
    }

    public Task PauseAsync(string? deviceId, CancellationToken cancellationToken)
        => ExecutePlayerCommandAsync(HttpMethod.Put, "/v1/me/player/pause", deviceId, cancellationToken);

    public Task SetShuffleAsync(bool enabled, string? deviceId, CancellationToken cancellationToken)
    {
        var path = $"/v1/me/player/shuffle?state={enabled.ToString().ToLowerInvariant()}";
        if (!string.IsNullOrWhiteSpace(deviceId))
            path += $"&device_id={Uri.EscapeDataString(deviceId)}";

        return ExecutePlayerCommandAsync(HttpMethod.Put, path, null, cancellationToken, isFullyQualifiedPath: true);
    }

    public Task SetRepeatAsync(string state, string? deviceId, CancellationToken cancellationToken)
    {
        var path = $"/v1/me/player/repeat?state={Uri.EscapeDataString(state)}";
        if (!string.IsNullOrWhiteSpace(deviceId))
            path += $"&device_id={Uri.EscapeDataString(deviceId)}";

        return ExecutePlayerCommandAsync(HttpMethod.Put, path, null, cancellationToken, isFullyQualifiedPath: true);
    }

    private async Task ExecutePlayerCommandAsync(
        HttpMethod method,
        string path,
        string? deviceId,
        CancellationToken cancellationToken,
        bool isFullyQualifiedPath = false,
        HttpContent? content = null)
    {
        var effectivePath = path;
        if (!isFullyQualifiedPath && !string.IsNullOrWhiteSpace(deviceId))
            effectivePath = $"{path}?device_id={Uri.EscapeDataString(deviceId)}";

        using var response = await SendAsync(method, effectivePath, cancellationToken, content);
        _ = response;
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string path,
        CancellationToken cancellationToken,
        HttpContent? content = null)
    {
        var client = _httpClientFactory.CreateClient("SpotifyApi");
        var accessToken = await _tokenService.GetAccessTokenAsync(cancellationToken);

        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Content = content;

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, cancellationToken);
        }
        catch (Exception ex)
        {
            throw new SpotifyServiceException(SpotifyFailureKind.Upstream, "Failed to reach Spotify API.", ex);
        }

        if (response.IsSuccessStatusCode)
            return response;

        var payload = await response.Content.ReadAsStringAsync(cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            response.Dispose();
            throw new SpotifyServiceException(SpotifyFailureKind.Unauthorized, "Spotify credentials are invalid or expired.");
        }

        if ((response.StatusCode == HttpStatusCode.NotFound || response.StatusCode == HttpStatusCode.Forbidden) &&
            SpotifyPayloadMapper.IsNoActiveDevice(payload))
        {
            response.Dispose();
            throw new SpotifyServiceException(SpotifyFailureKind.NoActiveDevice, "No active Spotify device found.");
        }

        if ((int)response.StatusCode >= 500 || response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            response.Dispose();
            throw new SpotifyServiceException(SpotifyFailureKind.Upstream, "Spotify service is currently unavailable.");
        }

        var message = SpotifyPayloadMapper.GetErrorMessage(payload);
        response.Dispose();
        throw new SpotifyServiceException(SpotifyFailureKind.BadRequest, message);
    }

    private static HttpContent? BuildPlayBody(SpotifyPlayRequest? request)
    {
        if (request is null)
            return null;

        var hasContext = !string.IsNullOrWhiteSpace(request.ContextUri);
        var hasUris = request.Uris is { Length: > 0 };
        var hasOffset = request.OffsetPosition.HasValue && request.OffsetPosition.Value >= 0;

        if (!hasContext && !hasUris)
            return null;

        var body = new SpotifyPlayBody
        {
            ContextUri = hasContext ? request.ContextUri : null,
            Uris = hasUris ? request.Uris : null,
            Offset = hasOffset ? new SpotifyPlayOffset { Position = request.OffsetPosition!.Value } : null
        };

        return JsonContent.Create(body);
    }

    private sealed class SpotifyPlayBody
    {
        [JsonPropertyName("context_uri")]
        public string? ContextUri { get; init; }

        [JsonPropertyName("uris")]
        public string[]? Uris { get; init; }

        [JsonPropertyName("offset")]
        public SpotifyPlayOffset? Offset { get; init; }
    }

    private sealed class SpotifyPlayOffset
    {
        [JsonPropertyName("position")]
        public int Position { get; init; }
    }
}

