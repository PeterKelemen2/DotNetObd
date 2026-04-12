using DotNetObd.Api.Models.Spotify;
using DotNetObd.Api.Services.Spotify;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DotNetObd.Api.Endpoints.Spotify;

public static class SpotifyEndpoints
{
    public static WebApplication MapSpotifyEndpoints(this WebApplication app)
    {
        var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("SpotifyEndpoints");
        var group = app.MapGroup("/api/spotify");

        group.MapGet("/auth/start", (
            SpotifyAuthStateStore stateStore,
            IOptions<DotNetObd.Api.Configuration.Spotify.SpotifyOptions> optionsAccessor) =>
        {
            var options = optionsAccessor.Value;
            if (string.IsNullOrWhiteSpace(options.ClientId))
                return Results.BadRequest(new { error = "Spotify:ClientId is not configured." });

            if (string.IsNullOrWhiteSpace(options.RedirectUri))
                return Results.BadRequest(new { error = "Spotify:RedirectUri is not configured." });

            var stateTtl = Math.Max(options.AuthStateTtlSeconds, 30);
            var state = stateStore.CreateState(TimeSpan.FromSeconds(stateTtl));

            var scope = string.Join(" ", options.Scopes);
            var authorizeUrl =
                $"{options.AccountsBaseUrl.TrimEnd('/')}/authorize" +
                $"?response_type=code" +
                $"&client_id={Uri.EscapeDataString(options.ClientId)}" +
                $"&redirect_uri={Uri.EscapeDataString(options.RedirectUri)}" +
                $"&scope={Uri.EscapeDataString(scope)}" +
                $"&state={Uri.EscapeDataString(state)}";

            return Results.Redirect(authorizeUrl, permanent: false);
        })
        .WithName("SpotifyAuthStart");

        group.MapGet("/auth/callback", async (
            [FromQuery] string? code,
            [FromQuery] string? state,
            SpotifyAuthStateStore stateStore,
            SpotifyTokenService tokenService,
            IOptions<DotNetObd.Api.Configuration.Spotify.SpotifyOptions> optionsAccessor,
            CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(code))
                return Results.BadRequest(new { error = "Missing code query parameter." });

            if (string.IsNullOrWhiteSpace(state) || !stateStore.TryConsumeState(state))
                return Results.BadRequest(new { error = "Invalid or expired state." });

            var redirectUri = optionsAccessor.Value.RedirectUri;
            if (string.IsNullOrWhiteSpace(redirectUri))
                return Results.BadRequest(new { error = "Spotify:RedirectUri is not configured." });

            try
            {
                var tokenResult = await tokenService.ExchangeAuthorizationCodeAsync(code, redirectUri, cancellationToken);
                var response = new SpotifyAuthCallbackResponse(
                    "Authorization code exchange completed. Store the refresh token in user-secrets/env vars.",
                    !string.IsNullOrWhiteSpace(tokenResult.RefreshToken),
                    tokenResult.RefreshToken);

                return Results.Ok(response);
            }
            catch (SpotifyServiceException ex)
            {
                LogSpotifyError(logger, ex, "SpotifyAuthCallback");
                return ToHttpResult(ex);
            }
        })
        .WithName("SpotifyAuthCallback");

        group.MapGet("/playlists", async (
            int? limit,
            int? offset,
            SpotifyApiClient client,
            CancellationToken cancellationToken) =>
        {
            var pageLimit = limit ?? 50;
            var pageOffset = offset ?? 0;

            if (pageLimit is < 1 or > 50)
                return Results.BadRequest(new { error = "limit must be between 1 and 50." });

            if (pageOffset < 0)
                return Results.BadRequest(new { error = "offset must be greater than or equal to 0." });

            try
            {
                var result = await client.GetPlaylistsAsync(pageLimit, pageOffset, cancellationToken);
                return Results.Ok(result);
            }
            catch (SpotifyServiceException ex)
            {
                LogSpotifyError(logger, ex, "GetSpotifyPlaylists");
                return ToHttpResult(ex);
            }
        })
        .WithName("GetSpotifyPlaylists");

        group.MapGet("/playlists/{playlistId}/tracks", async (
            string playlistId,
            int? limit,
            int? offset,
            SpotifyApiClient client,
            CancellationToken cancellationToken) =>
        {
            var pageLimit = limit ?? 50;
            var pageOffset = offset ?? 0;

            if (string.IsNullOrWhiteSpace(playlistId))
                return Results.BadRequest(new { error = "playlistId is required." });

            if (pageLimit is < 1 or > 50)
                return Results.BadRequest(new { error = "limit must be between 1 and 50." });

            if (pageOffset < 0)
                return Results.BadRequest(new { error = "offset must be greater than or equal to 0." });

            try
            {
                var result = await client.GetPlaylistTracksAsync(playlistId, pageLimit, pageOffset, cancellationToken);
                return Results.Ok(result);
            }
            catch (SpotifyServiceException ex)
            {
                LogSpotifyError(logger, ex, "GetSpotifyPlaylistTracks");
                return ToHttpResult(ex);
            }
        })
        .WithName("GetSpotifyPlaylistTracks");

        group.MapPost("/playback/next", async (
            [FromBody] SpotifyPlaybackDeviceRequest? request,
            SpotifyApiClient client,
            CancellationToken cancellationToken) =>
        {
            try
            {
                await client.SkipNextAsync(request?.DeviceId, cancellationToken);
                return Results.Ok();
            }
            catch (SpotifyServiceException ex)
            {
                LogSpotifyError(logger, ex, "SpotifyPlaybackNext");
                return ToHttpResult(ex);
            }
        })
        .WithName("SpotifyPlaybackNext");

        group.MapPost("/playback/previous", async (
            [FromBody] SpotifyPlaybackDeviceRequest? request,
            SpotifyApiClient client,
            CancellationToken cancellationToken) =>
        {
            try
            {
                await client.SkipPreviousAsync(request?.DeviceId, cancellationToken);
                return Results.Ok();
            }
            catch (SpotifyServiceException ex)
            {
                LogSpotifyError(logger, ex, "SpotifyPlaybackPrevious");
                return ToHttpResult(ex);
            }
        })
        .WithName("SpotifyPlaybackPrevious");

        group.MapPost("/playback/play", async (
            [FromBody] SpotifyPlayRequest? request,
            SpotifyApiClient client,
            CancellationToken cancellationToken) =>
        {
            try
            {
                await client.PlayAsync(request, cancellationToken);
                return Results.Ok();
            }
            catch (SpotifyServiceException ex)
            {
                LogSpotifyError(logger, ex, "SpotifyPlaybackPlay");
                return ToHttpResult(ex);
            }
        })
        .WithName("SpotifyPlaybackPlay");

        group.MapPost("/playback/pause", async (
            [FromBody] SpotifyPlaybackDeviceRequest? request,
            SpotifyApiClient client,
            CancellationToken cancellationToken) =>
        {
            try
            {
                await client.PauseAsync(request?.DeviceId, cancellationToken);
                return Results.Ok();
            }
            catch (SpotifyServiceException ex)
            {
                LogSpotifyError(logger, ex, "SpotifyPlaybackPause");
                return ToHttpResult(ex);
            }
        })
        .WithName("SpotifyPlaybackPause");

        group.MapGet("/playback/current", async (
            SpotifyApiClient client,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var result = await client.GetCurrentPlaybackAsync(cancellationToken);
                return Results.Ok(result);
            }
            catch (SpotifyServiceException ex)
            {
                LogSpotifyError(logger, ex, "SpotifyPlaybackCurrent");
                return ToHttpResult(ex);
            }
        })
        .WithName("SpotifyPlaybackCurrent");

        group.MapPost("/playback/shuffle", async (
            [FromBody] SpotifyShuffleRequest request,
            SpotifyApiClient client,
            CancellationToken cancellationToken) =>
        {
            try
            {
                await client.SetShuffleAsync(request.State, request.DeviceId, cancellationToken);
                return Results.Ok();
            }
            catch (SpotifyServiceException ex)
            {
                LogSpotifyError(logger, ex, "SpotifyPlaybackShuffle");
                return ToHttpResult(ex);
            }
        })
        .WithName("SpotifyPlaybackShuffle");

        group.MapPost("/playback/repeat", async (
            [FromBody] SpotifyRepeatRequest request,
            SpotifyApiClient client,
            CancellationToken cancellationToken) =>
        {
            if (!IsValidRepeatState(request.State))
                return Results.BadRequest(new { error = "state must be one of: off, context, track." });

            try
            {
                await client.SetRepeatAsync(request.State, request.DeviceId, cancellationToken);
                return Results.Ok();
            }
            catch (SpotifyServiceException ex)
            {
                LogSpotifyError(logger, ex, "SpotifyPlaybackRepeat");
                return ToHttpResult(ex);
            }
        })
        .WithName("SpotifyPlaybackRepeat");

        return app;
    }

    private static bool IsValidRepeatState(string state)
        => string.Equals(state, "off", StringComparison.OrdinalIgnoreCase)
           || string.Equals(state, "context", StringComparison.OrdinalIgnoreCase)
           || string.Equals(state, "track", StringComparison.OrdinalIgnoreCase);

    private static void LogSpotifyError(ILogger logger, SpotifyServiceException ex, string endpointName)
    {
        var statusCode = ex.Kind switch
        {
            SpotifyFailureKind.Unauthorized => StatusCodes.Status401Unauthorized,
            SpotifyFailureKind.Forbidden => StatusCodes.Status403Forbidden,
            SpotifyFailureKind.NoActiveDevice => StatusCodes.Status409Conflict,
            SpotifyFailureKind.NetworkError => StatusCodes.Status503ServiceUnavailable,
            SpotifyFailureKind.Upstream => StatusCodes.Status502BadGateway,
            _ => StatusCodes.Status400BadRequest
        };

        logger.LogWarning(ex,
            "Spotify endpoint {Endpoint} failed. Kind={Kind}, Status={StatusCode}, Message={Message}",
            endpointName,
            ex.Kind,
            statusCode,
            ex.Message);
    }

    private static IResult ToHttpResult(SpotifyServiceException ex)
    {
        var statusCode = ex.Kind switch
        {
            SpotifyFailureKind.Unauthorized => StatusCodes.Status401Unauthorized,
            SpotifyFailureKind.Forbidden => StatusCodes.Status403Forbidden,
            SpotifyFailureKind.NoActiveDevice => StatusCodes.Status409Conflict,
            SpotifyFailureKind.NetworkError => StatusCodes.Status503ServiceUnavailable,
            SpotifyFailureKind.Upstream => StatusCodes.Status502BadGateway,
            _ => StatusCodes.Status400BadRequest
        };

        return Results.Json(new { error = ex.Message }, statusCode: statusCode);
    }
}

