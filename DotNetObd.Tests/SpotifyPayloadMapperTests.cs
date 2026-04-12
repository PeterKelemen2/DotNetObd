using DotNetObd.Api.Services.Spotify;

namespace DotNetObd.Tests;

public class SpotifyPayloadMapperTests
{
    [Test]
    public void MapPlaylists_ParsesPagingAndItems()
    {
        const string payload = """
                               {
                                 "limit": 2,
                                 "offset": 0,
                                 "total": 10,
                                 "next": "https://next",
                                 "previous": null,
                                 "items": [
                                   {
                                     "id": "p1",
                                     "name": "Roadtrip",
                                     "images": [
                                       { "url": "https://img-small", "width": 64, "height": 64 },
                                       { "url": "https://img-big", "width": 300, "height": 300 }
                                     ],
                                     "tracks": { "total": 22 }
                                   }
                                 ]
                               }
                               """;

        var result = SpotifyPayloadMapper.MapPlaylists(payload);

        Assert.That(result.Limit, Is.EqualTo(2));
        Assert.That(result.Total, Is.EqualTo(10));
        Assert.That(result.Items, Has.Count.EqualTo(1));
        Assert.That(result.Items[0].ImageUrl, Is.EqualTo("https://img-big"));
        Assert.That(result.Items[0].TrackCount, Is.EqualTo(22));
    }

    [Test]
    public void MapPlaylists_AllowsNullNumericFields()
    {
        const string payload = """
                               {
                                 "limit": null,
                                 "offset": 0,
                                 "total": 1,
                                 "items": [
                                   {
                                     "id": "p2",
                                     "name": "Null Numbers",
                                     "images": [
                                       { "url": "https://img-null", "width": null, "height": null }
                                     ],
                                     "tracks": { "total": null }
                                   }
                                 ]
                               }
                               """;

        var result = SpotifyPayloadMapper.MapPlaylists(payload);

        Assert.That(result.Limit, Is.EqualTo(0));
        Assert.That(result.Items, Has.Count.EqualTo(1));
        Assert.That(result.Items[0].ImageUrl, Is.EqualTo("https://img-null"));
        Assert.That(result.Items[0].TrackCount, Is.EqualTo(0));
    }

    [Test]
    public void MapPlaylists_ParsesTrackCountFromString()
    {
        const string payload = """
                               {
                                 "limit": 1,
                                 "offset": 0,
                                 "total": 1,
                                 "items": [
                                   {
                                     "id": "p3",
                                     "name": "String Count",
                                     "images": [],
                                     "tracks": { "total": "42" }
                                   }
                                 ]
                               }
                               """;

        var result = SpotifyPayloadMapper.MapPlaylists(payload);

        Assert.That(result.Items, Has.Count.EqualTo(1));
        Assert.That(result.Items[0].TrackCount, Is.EqualTo(42));
    }

    [Test]
    public void MapPlaylists_ParsesTrackCountFromItemsTotalFallback()
    {
        const string payload = """
                               {
                                 "limit": 1,
                                 "offset": 0,
                                 "total": 1,
                                 "items": [
                                   {
                                     "id": "p4",
                                     "name": "Items Total",
                                     "images": [],
                                     "items": { "total": 18 }
                                   }
                                 ]
                               }
                               """;

        var result = SpotifyPayloadMapper.MapPlaylists(payload);

        Assert.That(result.Items, Has.Count.EqualTo(1));
        Assert.That(result.Items[0].TrackCount, Is.EqualTo(18));
    }

    [Test]
    public void MapPlaylistTracks_ParsesTrackFields()
    {
        const string payload = """
                               {
                                 "limit": 1,
                                 "offset": 0,
                                 "total": 1,
                                 "next": null,
                                 "previous": null,
                                 "items": [
                                   {
                                     "track": {
                                       "id": "t1",
                                       "name": "Song A",
                                        "duration_ms": 215000,
                                        "track_number": 7,
                                       "artists": [
                                         { "name": "Artist One" },
                                         { "name": "Artist Two" }
                                       ],
                                       "album": {
                                         "name": "Album X",
                                         "images": [
                                           { "url": "https://album-img", "width": 300, "height": 300 }
                                         ]
                                       }
                                     }
                                   }
                                 ]
                               }
                               """;

        var result = SpotifyPayloadMapper.MapPlaylistTracks(payload);

        Assert.That(result.Items, Has.Count.EqualTo(1));
        Assert.That(result.Items[0].SongName, Is.EqualTo("Song A"));
        Assert.That(result.Items[0].AlbumName, Is.EqualTo("Album X"));
        Assert.That(result.Items[0].ArtistNames, Is.EqualTo(new[] { "Artist One", "Artist Two" }));
        Assert.That(result.Items[0].ImageUrl, Is.EqualTo("https://album-img"));
        Assert.That(result.Items[0].DurationMs, Is.EqualTo(215000));
        Assert.That(result.Items[0].TrackNumber, Is.EqualTo(7));
    }

    [Test]
    public void MapPlaylistTracks_AllowsNullNumericFields()
    {
        const string payload = """
                               {
                                 "limit": 1,
                                 "offset": 0,
                                 "total": 1,
                                 "items": [
                                   {
                                     "track": {
                                       "id": "t2",
                                       "name": "Song B",
                                       "duration_ms": null,
                                       "track_number": null,
                                       "artists": [],
                                       "album": {
                                         "name": "Album Y",
                                         "images": []
                                       }
                                     }
                                   }
                                 ]
                               }
                               """;

        var result = SpotifyPayloadMapper.MapPlaylistTracks(payload);

        Assert.That(result.Items, Has.Count.EqualTo(1));
        Assert.That(result.Items[0].DurationMs, Is.EqualTo(0));
        Assert.That(result.Items[0].TrackNumber, Is.EqualTo(0));
    }

    [Test]
    public void MapPlaylistTracks_ParsesNestedTracksObjectShape()
    {
        const string payload = """
                               {
                                 "id": "playlist-1",
                                 "tracks": {
                                   "limit": 1,
                                   "offset": 0,
                                   "total": 1,
                                   "next": null,
                                   "previous": null,
                                   "items": [
                                     {
                                       "item": {
                                         "id": "t3",
                                         "name": "Song C",
                                         "duration_ms": 180000,
                                         "track_number": 3,
                                         "artists": [
                                           { "name": "Artist Three" }
                                         ],
                                         "album": {
                                           "name": "Album Z",
                                           "images": [
                                             { "url": "https://album-z", "width": 200, "height": 200 }
                                           ]
                                         }
                                       }
                                     }
                                   ]
                                 }
                               }
                               """;

        var result = SpotifyPayloadMapper.MapPlaylistTracks(payload);

        Assert.That(result.Limit, Is.EqualTo(1));
        Assert.That(result.Total, Is.EqualTo(1));
        Assert.That(result.Items, Has.Count.EqualTo(1));
        Assert.That(result.Items[0].Id, Is.EqualTo("t3"));
        Assert.That(result.Items[0].SongName, Is.EqualTo("Song C"));
        Assert.That(result.Items[0].DurationMs, Is.EqualTo(180000));
        Assert.That(result.Items[0].TrackNumber, Is.EqualTo(3));
    }

    [Test]
    public void MapPlaylistTracks_ParsesRootItemsPagingShape()
    {
        const string payload = """
                               {
                                 "id": "playlist-2",
                                 "items": {
                                   "limit": 100,
                                   "offset": 0,
                                   "total": 1,
                                   "next": null,
                                   "previous": null,
                                   "items": [
                                     {
                                       "item": {
                                         "id": "t4",
                                         "name": "Runaway",
                                         "duration_ms": 183973,
                                         "track_number": 6,
                                         "artists": [
                                           { "name": "Linkin Park" }
                                         ],
                                         "album": {
                                           "name": "Hybrid Theory",
                                           "images": [
                                             { "url": "https://album-ht", "width": 300, "height": 300 }
                                           ]
                                         }
                                       }
                                     }
                                   ]
                                 }
                               }
                               """;

        var result = SpotifyPayloadMapper.MapPlaylistTracks(payload);

        Assert.That(result.Limit, Is.EqualTo(100));
        Assert.That(result.Total, Is.EqualTo(1));
        Assert.That(result.Items, Has.Count.EqualTo(1));
        Assert.That(result.Items[0].Id, Is.EqualTo("t4"));
        Assert.That(result.Items[0].SongName, Is.EqualTo("Runaway"));
        Assert.That(result.Items[0].DurationMs, Is.EqualTo(183973));
        Assert.That(result.Items[0].TrackNumber, Is.EqualTo(6));
    }

    [Test]
    public void MapCurrentPlayback_ParsesTrackMetadata()
    {
        const string payload = """
                               {
                                 "is_playing": true,
                                 "progress_ms": 12456,
                                 "item": {
                                   "id": "ct1",
                                   "name": "Current Song",
                                   "duration_ms": 210000,
                                   "artists": [
                                     { "name": "Artist A" },
                                     { "name": "Artist B" }
                                   ],
                                   "album": {
                                     "name": "Current Album",
                                     "images": [
                                       { "url": "https://current-img", "width": 300, "height": 300 }
                                     ]
                                   }
                                 }
                               }
                               """;

        var result = SpotifyPayloadMapper.MapCurrentPlayback(payload);

        Assert.That(result.IsPlaying, Is.True);
        Assert.That(result.TrackId, Is.EqualTo("ct1"));
        Assert.That(result.SongName, Is.EqualTo("Current Song"));
        Assert.That(result.AlbumName, Is.EqualTo("Current Album"));
        Assert.That(result.ArtistNames, Is.EqualTo(new[] { "Artist A", "Artist B" }));
        Assert.That(result.ImageUrl, Is.EqualTo("https://current-img"));
        Assert.That(result.DurationMs, Is.EqualTo(210000));
        Assert.That(result.ProgressMs, Is.EqualTo(12456));
    }

    [Test]
    public void MapCurrentPlayback_HandlesMissingItem()
    {
        const string payload = """
                               {
                                 "is_playing": false,
                                 "progress_ms": 0
                               }
                               """;

        var result = SpotifyPayloadMapper.MapCurrentPlayback(payload);

        Assert.That(result.IsPlaying, Is.False);
        Assert.That(result.TrackId, Is.Null);
        Assert.That(result.SongName, Is.Null);
        Assert.That(result.ArtistNames, Is.Empty);
    }

    [Test]
    public void IsNoActiveDevice_ReturnsTrueForReasonCode()
    {
        const string payload = """
                               {
                                 "error": {
                                   "status": 404,
                                   "message": "Player command failed: No active device found",
                                   "reason": "NO_ACTIVE_DEVICE"
                                 }
                               }
                               """;

        Assert.That(SpotifyPayloadMapper.IsNoActiveDevice(payload), Is.True);
    }
}

