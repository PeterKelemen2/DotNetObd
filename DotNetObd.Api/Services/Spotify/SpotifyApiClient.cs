using DotNetObd.Api.Configuration.Spotify;
using DotNetObd.Api.Models.Spotify;
using Microsoft.Extensions.Options;
using SpotifyAPI.Web;

namespace DotNetObd.Api.Services.Spotify;

public class SpotifyApiClient
{
    private const string NetworkErrorMessage = "Could not reach Spotify service.";

    private readonly SpotifyTokenService _tokenService;
    private readonly SpotifyOptions _options;

    public SpotifyApiClient(
        SpotifyTokenService tokenService,
        IOptions<SpotifyOptions> options)
    {
        _tokenService = tokenService;
        _options = options.Value;
    }

    public async Task<SpotifyPagedResponse<SpotifyPlaylistSummaryDto>> GetPlaylistsAsync(
        int limit,
        int offset,
        CancellationToken cancellationToken)
    {
        var client = await CreateSpotifyClientAsync(cancellationToken);
        try
        {
            var paging = await client.Playlists.CurrentUsers(new PlaylistCurrentUsersRequest
            {
                Limit = limit,
                Offset = offset
            });

            var items = (paging.Items ?? [])
                .Where(p => !string.IsNullOrWhiteSpace(p.Id))
                .Select(p => new SpotifyPlaylistSummaryDto(
                    p.Id!,
                    p.Name ?? "",
                    PickLargestImageUrl(p.Images),
                    p.Items?.Total ?? 0))
                .ToList();

            return new SpotifyPagedResponse<SpotifyPlaylistSummaryDto>(
                paging.Limit ?? 0,
                paging.Offset ?? 0,
                paging.Total ?? 0,
                paging.Next,
                paging.Previous,
                items);
        }
        catch (APIException ex)
        {
            throw MapApiException(ex);
        }
    }

    public async Task<SpotifyPagedResponse<SpotifyPlaylistTrackDto>> GetPlaylistTracksAsync(
        string playlistId,
        int limit,
        int offset,
        CancellationToken cancellationToken)
    {
        var userClient = await CreateSpotifyClientAsync(cancellationToken);

        // Attempt 1: user token + configured market
        try
        {
            return await GetPlaylistTracksPageAsync(userClient, playlistId, limit, offset, _options.Market);
        }
        catch (APIException ex) when (IsRetryableWith403(ex))
        {
            // Swallow and fall through to the next attempt.
        }
        catch (APIException ex)
        {
            throw MapApiException(ex);
        }

        // Attempt 2: user token without market (market=from_token can be rejected for some public playlists)
        if (!string.IsNullOrWhiteSpace(_options.Market))
        {
            try
            {
                return await GetPlaylistTracksPageAsync(userClient, playlistId, limit, offset, null);
            }
            catch (APIException ex) when (ex.Response?.StatusCode == System.Net.HttpStatusCode.Forbidden)
            {
                // Swallow and fall through to client-credentials attempt.
            }
            catch (APIException ex)
            {
                throw MapApiException(ex);
            }
        }

        // Attempt 3: client credentials — try to bypass the user-ownership restriction for public
        // playlists. Spotify has been tightening CC access to this endpoint; if it returns 401
        // (or CC credentials are unavailable) we fall through to the descriptive 403 below
        // rather than propagating a confusing 401.
        try
        {
            var ccClient = await CreateClientCredentialsSpotifyClientAsync(cancellationToken);
            return await GetPlaylistTracksPageAsync(ccClient, playlistId, limit, offset, null);
        }
        catch (SpotifyServiceException)
        {
            // CC credentials unavailable or invalid — fall through.
        }
        catch (APIException ex) when (ex is APIUnauthorizedException)
        {
            // Spotify rejected the CC token for this endpoint — fall through.
        }
        catch (APIException ex)
        {
            throw MapApiException(ex);
        }

        // Attempt 4: playlist-details endpoint. In practice this can succeed for some public
        // playlists where the direct items endpoint is denied.
        try
        {
            return await GetPlaylistTracksFromPlaylistDetailsAsync(userClient, playlistId, limit, offset, _options.Market);
        }
        catch (APIException ex) when (IsRetryableWith403(ex))
        {
            // Swallow and retry once without market.
        }
        catch (APIException ex)
        {
            throw MapApiException(ex);
        }

        if (!string.IsNullOrWhiteSpace(_options.Market))
        {
            try
            {
                return await GetPlaylistTracksFromPlaylistDetailsAsync(userClient, playlistId, limit, offset, null);
            }
            catch (APIException ex)
            {
                throw MapApiException(ex);
            }
        }

        // All attempts exhausted. Spotify restricts /playlists/{id}/tracks to the playlist
        // owner and collaborators; public playlists owned by other users are not accessible
        // via the Web API with a user token, and Client Credentials are not accepted either.
        throw new SpotifyServiceException(
            SpotifyFailureKind.Forbidden,
            "This playlist is not accessible. Spotify only allows reading playlist tracks for playlists you own or collaborate on.");
    }



    private static bool IsRetryableWith403(APIException ex)
    {
        var statusCode = ex.Response?.StatusCode;

        if (statusCode == System.Net.HttpStatusCode.Forbidden)
            return true;

        // Some Spotify errors for market=from_token come back as 400 without a clear status in the SDK
        var message = ex.Message;
        return !string.IsNullOrWhiteSpace(message) &&
               (message.Contains("market", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("forbidden", StringComparison.OrdinalIgnoreCase));
    }

    private static async Task<SpotifyPagedResponse<SpotifyPlaylistTrackDto>> GetPlaylistTracksPageAsync(
        SpotifyClient client,
        string playlistId,
        int limit,
        int offset,
        string? market)
    {
        var request = new PlaylistGetItemsRequest
        {
            Limit = limit,
            Offset = offset
        };

        if (!string.IsNullOrWhiteSpace(market))
            request.Market = market;

        var paging = await client.Playlists.GetPlaylistItems(playlistId, request);

        var tracks = (paging.Items ?? [])
            .Select(i => ExtractFullTrack(i))
            .OfType<FullTrack>()
            .Where(t => !string.IsNullOrWhiteSpace(t.Id))
            .Select(t => new SpotifyPlaylistTrackDto(
                t.Id,
                t.Name,
                t.Album.Name,
                t.Artists.Select(a => a.Name).Where(n => !string.IsNullOrWhiteSpace(n)).ToArray(),
                PickLargestImageUrl(t.Album.Images),
                t.DurationMs,
                t.TrackNumber))
            .ToList();

        return new SpotifyPagedResponse<SpotifyPlaylistTrackDto>(
            paging.Limit ?? 0,
            paging.Offset ?? 0,
            paging.Total ?? 0,
            paging.Next,
            paging.Previous,
            tracks);
    }

    private static async Task<SpotifyPagedResponse<SpotifyPlaylistTrackDto>> GetPlaylistTracksFromPlaylistDetailsAsync(
        SpotifyClient client,
        string playlistId,
        int limit,
        int offset,
        string? market)
    {
        var playlist = await client.Playlists.Get(playlistId);
        var items = EnumeratePlaylistTrackEntries(playlist).ToList();

        var tracks = items
            .Skip(offset)
            .Take(limit)
            .Select(ExtractFullTrack)
            .OfType<FullTrack>()
            .Where(t => !string.IsNullOrWhiteSpace(t.Id))
            .Select(t => new SpotifyPlaylistTrackDto(
                t.Id,
                t.Name,
                t.Album.Name,
                t.Artists.Select(a => a.Name).Where(n => !string.IsNullOrWhiteSpace(n)).ToArray(),
                PickLargestImageUrl(t.Album.Images),
                t.DurationMs,
                t.TrackNumber))
            .ToList();

        var paging = playlist.Items;
        var total = paging?.Total ?? items.Count;
        var next = offset + limit < total ? $"{playlistId}/tracks?limit={limit}&offset={offset + limit}" : null;
        var previous = offset > 0 ? $"{playlistId}/tracks?limit={limit}&offset={Math.Max(0, offset - limit)}" : null;

        return new SpotifyPagedResponse<SpotifyPlaylistTrackDto>(
            limit,
            offset,
            total,
            next,
            previous,
            tracks);
    }

    public async Task<SpotifyCurrentPlaybackDto> GetCurrentPlaybackAsync(CancellationToken cancellationToken)
    {
        var client = await CreateSpotifyClientAsync(cancellationToken);
        try
        {
            var request = new PlayerCurrentPlaybackRequest();
            if (!string.IsNullOrWhiteSpace(_options.Market))
                request.Market = _options.Market;

            var playerInfo = await client.Player.GetCurrentPlayback(request);
            if (playerInfo is null)
            {
                return new SpotifyCurrentPlaybackDto(
                    false,
                    null,
                    null,
                    null,
                    [],
                    null,
                    0,
                    null,
                    null,
                    0);
            }

            var fullTrack = playerInfo.Item as FullTrack;
            return new SpotifyCurrentPlaybackDto(
                playerInfo.IsPlaying,
                fullTrack?.Id,
                fullTrack?.Name,
                fullTrack?.Album.Name,
                fullTrack is null ? [] : fullTrack.Artists.Select(a => a.Name).Where(n => !string.IsNullOrWhiteSpace(n)).ToArray(),
                PickLargestImageUrl(fullTrack?.Album.Images),
                fullTrack?.DurationMs ?? 0,
                playerInfo.RepeatState?.ToString()?.ToLowerInvariant(),
                playerInfo.ShuffleState,
                playerInfo.ProgressMs);
        }
        catch (APIException ex)
        {
            throw MapApiException(ex);
        }
        catch (Exception ex)
        {
            throw MapUnexpectedException(ex);
        }
    }

    public Task SkipNextAsync(string? deviceId, CancellationToken cancellationToken)
        => ExecutePlayerCommandAsync(client => client.Player.SkipNext(new PlayerSkipNextRequest
        {
            DeviceId = deviceId
        }), cancellationToken);

    public Task SkipPreviousAsync(string? deviceId, CancellationToken cancellationToken)
        => ExecutePlayerCommandAsync(client => client.Player.SkipPrevious(new PlayerSkipPreviousRequest
        {
            DeviceId = deviceId
        }), cancellationToken);

    public Task PlayAsync(SpotifyPlayRequest? request, CancellationToken cancellationToken)
    {
        var playRequest = new PlayerResumePlaybackRequest
        {
            DeviceId = request?.DeviceId,
            ContextUri = request?.ContextUri,
            Uris = request?.Uris
        };

        if (request?.OffsetPosition is >= 0)
            playRequest.OffsetParam = new PlayerResumePlaybackRequest.Offset { Position = request.OffsetPosition.Value };

        return ExecutePlayerCommandAsync(client => client.Player.ResumePlayback(playRequest), cancellationToken);
    }

    public Task PauseAsync(string? deviceId, CancellationToken cancellationToken)
        => ExecutePlayerCommandAsync(client => client.Player.PausePlayback(new PlayerPausePlaybackRequest
        {
            DeviceId = deviceId
        }), cancellationToken);

    public Task SetShuffleAsync(bool enabled, string? deviceId, CancellationToken cancellationToken)
    {
        return ExecutePlayerCommandAsync(client => client.Player.SetShuffle(new PlayerShuffleRequest(enabled)
        {
            DeviceId = deviceId
        }), cancellationToken);
    }

    public Task SetRepeatAsync(string state, string? deviceId, CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<PlayerSetRepeatRequest.State>(state, true, out var repeatState))
            throw new SpotifyServiceException(SpotifyFailureKind.BadRequest, "Invalid repeat mode.");

        return ExecutePlayerCommandAsync(client => client.Player.SetRepeat(new PlayerSetRepeatRequest(repeatState)
        {
            DeviceId = deviceId
        }), cancellationToken);
    }

    private async Task ExecutePlayerCommandAsync(Func<SpotifyClient, Task> action, CancellationToken cancellationToken)
    {
        var client = await CreateSpotifyClientAsync(cancellationToken);
        try
        {
            await action(client);
        }
        catch (APIException ex)
        {
            throw MapApiException(ex);
        }
        catch (Exception ex)
        {
            throw MapUnexpectedException(ex);
        }
    }

    private async Task<SpotifyClient> CreateSpotifyClientAsync(CancellationToken cancellationToken)
    {
        var accessToken = await _tokenService.GetAccessTokenAsync(cancellationToken);
        return new SpotifyClient(accessToken);
    }

    private async Task<SpotifyClient> CreateClientCredentialsSpotifyClientAsync(CancellationToken cancellationToken)
    {
        var accessToken = await _tokenService.GetClientCredentialsTokenAsync(cancellationToken);
        return new SpotifyClient(accessToken);
    }

    private static SpotifyServiceException MapApiException(APIException ex)
    {
        if (ex is APIUnauthorizedException)
            return new SpotifyServiceException(SpotifyFailureKind.Unauthorized, "Spotify credentials are invalid or expired.", ex);

        if (IsSpotify443Error(ex))
            return new SpotifyServiceException(SpotifyFailureKind.NetworkError, NetworkErrorMessage, ex);

        var statusCode = ex.Response?.StatusCode;
        var message = ex.Message;

        if (!string.IsNullOrWhiteSpace(message) && message.Contains("No active device", StringComparison.OrdinalIgnoreCase))
            return new SpotifyServiceException(SpotifyFailureKind.NoActiveDevice, "No active Spotify device found.", ex);

        if (ex is APITooManyRequestsException || (statusCode.HasValue && (int)statusCode.Value >= 500))
            return new SpotifyServiceException(SpotifyFailureKind.Upstream, "Spotify service is currently unavailable.", ex);

        if (statusCode == System.Net.HttpStatusCode.Forbidden)
            return new SpotifyServiceException(SpotifyFailureKind.Forbidden, "Access to this Spotify resource is forbidden.", ex);

        return new SpotifyServiceException(SpotifyFailureKind.BadRequest, message, ex);
    }

    private static SpotifyServiceException MapUnexpectedException(Exception ex)
    {
        if (IsSpotify443Error(ex))
            return new SpotifyServiceException(SpotifyFailureKind.NetworkError, NetworkErrorMessage, ex);

        return new SpotifyServiceException(SpotifyFailureKind.Upstream, "Spotify request failed unexpectedly.", ex);
    }

    private static bool IsSpotify443Error(Exception ex)
    {
        if (ex is APIException apiEx)
        {
            var statusCode = apiEx.Response?.StatusCode;
            if (statusCode.HasValue && (int)statusCode.Value == 443)
                return true;
        }

        var message = ex.Message;
        if (!string.IsNullOrWhiteSpace(message) && message.Contains("443", StringComparison.Ordinal))
            return true;

        return ex.InnerException is not null && IsSpotify443Error(ex.InnerException);
    }

    private static string? PickLargestImageUrl(IList<Image>? images)
    {
        if (images is null || images.Count == 0)
            return null;

        Image? best = null;
        var bestArea = -1;
        foreach (var image in images)
        {
            var width = image.Width;
            var height = image.Height;
            var area = width * height;
            if (area > bestArea)
            {
                bestArea = area;
                best = image;
            }
        }

        return best?.Url;
    }

    private static FullTrack? ExtractFullTrack(object playlistEntry)
    {
        var type = playlistEntry.GetType();

        foreach (var propName in new[] { "Track", "Item" })
        {
            var prop = type.GetProperty(propName);
            var value = prop?.GetValue(playlistEntry);
            if (value is FullTrack fullTrack)
                return fullTrack;

            if (value is IPlayableItem playable && playable is FullTrack asTrack)
                return asTrack;
        }

        return null;
    }

    private static IEnumerable<object> EnumeratePlaylistTrackEntries(FullPlaylist playlist)
    {
        if (playlist.Items?.Items is { Count: > 0 })
            return playlist.Items.Items.Cast<object>();

#pragma warning disable CS0618
        if (playlist.Tracks?.Items is { Count: > 0 })
            return playlist.Tracks.Items.Cast<object>();
#pragma warning restore CS0618

        return [];
    }
}

