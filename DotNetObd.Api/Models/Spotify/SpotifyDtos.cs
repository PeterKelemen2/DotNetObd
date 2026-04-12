// ReSharper disable NotAccessedPositionalProperty.Global
// Properties are accessed by System.Text.Json via reflection at serialization time.
namespace DotNetObd.Api.Models.Spotify;

public record SpotifyPagedResponse<T>(
    int Limit,
    int Offset,
    int Total,
    string? Next,
    string? Previous,
    IReadOnlyList<T> Items);

public record SpotifyPlaylistSummaryDto(
    string Id,
    string Name,
    string? ImageUrl,
    int TrackCount);

public record SpotifyPlaylistTrackDto(
    string Id,
    string SongName,
    string AlbumName,
    string[] ArtistNames,
    string? ImageUrl,
    int DurationMs,
    int TrackNumber);

public record SpotifyCurrentPlaybackDto(
    bool IsPlaying,
    string? TrackId,
    string? SongName,
    string? AlbumName,
    string[] ArtistNames,
    string? ImageUrl,
    int DurationMs,
    string? RepeatState,
    bool? ShuffleState,
    int ProgressMs);

public record SpotifyPlaybackDeviceRequest(string? DeviceId);

public record SpotifyPlayRequest(
    string? DeviceId,
    string? ContextUri,
    int? OffsetPosition,
    string[]? Uris);

public record SpotifyShuffleRequest(bool State, string? DeviceId);

public record SpotifyRepeatRequest(string State, string? DeviceId);

