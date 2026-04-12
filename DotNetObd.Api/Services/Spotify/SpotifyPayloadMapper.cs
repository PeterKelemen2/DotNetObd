using System.Text.Json;
using DotNetObd.Api.Models.Spotify;

namespace DotNetObd.Api.Services.Spotify;

public static class SpotifyPayloadMapper
{
    public static SpotifyPagedResponse<SpotifyPlaylistSummaryDto> MapPlaylists(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var items = new List<SpotifyPlaylistSummaryDto>();
        if (root.TryGetProperty("items", out var itemArray) && itemArray.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in itemArray.EnumerateArray())
            {
                var id = item.TryGetProperty("id", out var idElement) ? idElement.GetString() ?? "" : "";
                if (string.IsNullOrWhiteSpace(id))
                    continue;

                var name = item.TryGetProperty("name", out var nameElement) ? nameElement.GetString() ?? "" : "";
                var trackCount = ExtractPlaylistTrackCount(item);

                items.Add(new SpotifyPlaylistSummaryDto(
                    id,
                    name,
                    PickLargestImageUrl(item),
                    trackCount));
            }
        }

        return new SpotifyPagedResponse<SpotifyPlaylistSummaryDto>(
            GetInt(root, "limit"),
            GetInt(root, "offset"),
            GetInt(root, "total"),
            GetStringOrNull(root, "next"),
            GetStringOrNull(root, "previous"),
            items);
    }

    public static SpotifyPagedResponse<SpotifyPlaylistTrackDto> MapPlaylistTracks(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        JsonElement pagingRoot;
        if (root.TryGetProperty("tracks", out var tracksRoot) && tracksRoot.ValueKind == JsonValueKind.Object)
        {
            pagingRoot = tracksRoot;
        }
        else if (root.TryGetProperty("items", out var itemsRoot) && itemsRoot.ValueKind == JsonValueKind.Object)
        {
            // Some payloads place paging under root.items instead of root.tracks.
            pagingRoot = itemsRoot;
        }
        else
        {
            pagingRoot = root;
        }

        var items = new List<SpotifyPlaylistTrackDto>();
        if (pagingRoot.TryGetProperty("items", out var itemArray) && itemArray.ValueKind == JsonValueKind.Array)
        {
            foreach (var wrapper in itemArray.EnumerateArray())
            {
                JsonElement track;
                if (wrapper.TryGetProperty("track", out var fromTrack) && fromTrack.ValueKind == JsonValueKind.Object)
                    track = fromTrack;
                else if (wrapper.TryGetProperty("item", out var fromItem) && fromItem.ValueKind == JsonValueKind.Object)
                    track = fromItem;
                else if (wrapper.ValueKind == JsonValueKind.Object)
                    track = wrapper;
                else
                    continue;

                var id = GetStringOrNull(track, "id") ?? "";
                if (string.IsNullOrWhiteSpace(id))
                    continue;

                var name = GetStringOrNull(track, "name") ?? "";
                var durationMs = track.TryGetProperty("duration_ms", out var durationElement)
                    ? ReadIntOrDefault(durationElement)
                    : 0;
                var trackNumber = track.TryGetProperty("track_number", out var trackNumberElement)
                    ? ReadIntOrDefault(trackNumberElement)
                    : 0;
                var albumName = "";
                string? imageUrl = null;
                if (track.TryGetProperty("album", out var album) && album.ValueKind == JsonValueKind.Object)
                {
                    albumName = GetStringOrNull(album, "name") ?? "";
                    imageUrl = PickLargestImageUrl(album);
                }

                var artists = new List<string>();
                if (track.TryGetProperty("artists", out var artistArray) && artistArray.ValueKind == JsonValueKind.Array)
                {
                    foreach (var artist in artistArray.EnumerateArray())
                    {
                        var artistName = GetStringOrNull(artist, "name");
                        if (!string.IsNullOrWhiteSpace(artistName))
                            artists.Add(artistName);
                    }
                }

                items.Add(new SpotifyPlaylistTrackDto(id, name, albumName, artists.ToArray(), imageUrl, durationMs, trackNumber));
            }
        }

        return new SpotifyPagedResponse<SpotifyPlaylistTrackDto>(
            GetInt(pagingRoot, "limit"),
            GetInt(pagingRoot, "offset"),
            GetInt(pagingRoot, "total"),
            GetStringOrNull(pagingRoot, "next"),
            GetStringOrNull(pagingRoot, "previous"),
            items);
    }

    public static SpotifyCurrentPlaybackDto MapCurrentPlayback(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var isPlaying = root.TryGetProperty("is_playing", out var isPlayingElement) &&
                        isPlayingElement.ValueKind == JsonValueKind.True;
        var progressMs = root.TryGetProperty("progress_ms", out var progressElement)
            ? ReadIntOrDefault(progressElement)
            : 0;

        if (!root.TryGetProperty("item", out var item) || item.ValueKind != JsonValueKind.Object)
            return new SpotifyCurrentPlaybackDto(isPlaying, null, null, null, [], null, 0, null, null, progressMs);

        var trackId = GetStringOrNull(item, "id");
        var songName = GetStringOrNull(item, "name");
        var durationMs = item.TryGetProperty("duration_ms", out var durationElement)
            ? ReadIntOrDefault(durationElement)
            : 0;

        var albumName = "";
        string? imageUrl = null;
        if (item.TryGetProperty("album", out var album) && album.ValueKind == JsonValueKind.Object)
        {
            albumName = GetStringOrNull(album, "name") ?? "";
            imageUrl = PickLargestImageUrl(album);
        }

        var artistNames = new List<string>();
        if (item.TryGetProperty("artists", out var artistArray) && artistArray.ValueKind == JsonValueKind.Array)
        {
            foreach (var artist in artistArray.EnumerateArray())
            {
                var artistName = GetStringOrNull(artist, "name");
                if (!string.IsNullOrWhiteSpace(artistName))
                    artistNames.Add(artistName);
            }
        }

        return new SpotifyCurrentPlaybackDto(
            isPlaying,
            trackId,
            songName,
            albumName,
            artistNames.ToArray(),
            imageUrl,
            durationMs,
            GetStringOrNull(root, "repeat_state"),
            root.TryGetProperty("shuffle_state", out var shuffleStateElement) ? shuffleStateElement.ValueKind == JsonValueKind.True : null,
            progressMs);
    }

    public static string GetErrorMessage(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("error", out var errorElement))
            {
                if (errorElement.ValueKind == JsonValueKind.String)
                    return errorElement.GetString() ?? "Spotify request failed.";

                if (errorElement.ValueKind == JsonValueKind.Object &&
                    errorElement.TryGetProperty("message", out var messageElement))
                {
                    return messageElement.GetString() ?? "Spotify request failed.";
                }
            }
        }
        catch
        {
            // Ignore parsing failures and use fallback.
        }

        return "Spotify request failed.";
    }

    public static bool IsNoActiveDevice(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("error", out var errorElement) &&
                errorElement.ValueKind == JsonValueKind.Object)
            {
                if (errorElement.TryGetProperty("reason", out var reasonElement))
                {
                    var reason = reasonElement.GetString();
                    if (string.Equals(reason, "NO_ACTIVE_DEVICE", StringComparison.OrdinalIgnoreCase))
                        return true;
                }

                if (errorElement.TryGetProperty("message", out var messageElement))
                {
                    var message = messageElement.GetString();
                    if (!string.IsNullOrWhiteSpace(message) &&
                        message.Contains("No active device", StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
        }
        catch
        {
            // Ignore parsing failures and treat as generic failure.
        }

        return false;
    }

    private static int GetInt(JsonElement element, string propertyName)
        => element.TryGetProperty(propertyName, out var valueElement)
            ? ReadIntOrDefault(valueElement)
            : 0;

    private static string? GetStringOrNull(JsonElement element, string propertyName)
        => element.TryGetProperty(propertyName, out var valueElement) ? valueElement.GetString() : null;

    private static string? PickLargestImageUrl(JsonElement element)
    {
        if (!element.TryGetProperty("images", out var images) || images.ValueKind != JsonValueKind.Array)
            return null;

        string? bestUrl = null;
        var bestArea = -1;

        foreach (var image in images.EnumerateArray())
        {
            var url = GetStringOrNull(image, "url");
            if (string.IsNullOrWhiteSpace(url))
                continue;

            var width = image.TryGetProperty("width", out var widthElement)
                ? ReadIntOrDefault(widthElement)
                : 0;
            var height = image.TryGetProperty("height", out var heightElement)
                ? ReadIntOrDefault(heightElement)
                : 0;
            var area = width * height;

            if (area > bestArea)
            {
                bestArea = area;
                bestUrl = url;
            }
        }

        return bestUrl;
    }

    private static int ExtractPlaylistTrackCount(JsonElement playlistItem)
    {
        if (playlistItem.TryGetProperty("tracks", out var tracksElement))
        {
            // Typical Spotify shape: tracks.total
            if (tracksElement.ValueKind == JsonValueKind.Object &&
                tracksElement.TryGetProperty("total", out var tracksTotalElement))
                return ReadIntOrDefault(tracksTotalElement);

            // Defensive fallback in case upstream shape differs.
            if (tracksElement.ValueKind == JsonValueKind.Number || tracksElement.ValueKind == JsonValueKind.String)
                return ReadIntOrDefault(tracksElement);
        }

        // Some docs/samples show items.total under each playlist object.
        if (playlistItem.TryGetProperty("items", out var itemsElement))
        {
            if (itemsElement.ValueKind == JsonValueKind.Object &&
                itemsElement.TryGetProperty("total", out var itemsTotalElement))
                return ReadIntOrDefault(itemsTotalElement);

            if (itemsElement.ValueKind == JsonValueKind.Number || itemsElement.ValueKind == JsonValueKind.String)
                return ReadIntOrDefault(itemsElement);
        }

        return 0;
    }

    private static int ReadIntOrDefault(JsonElement element, int defaultValue = 0)
    {
        if (element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out var numericValue))
            return numericValue;

        if (element.ValueKind == JsonValueKind.String)
        {
            var text = element.GetString();
            if (int.TryParse(text, out var parsedValue))
                return parsedValue;
        }

        return defaultValue;
    }
}

