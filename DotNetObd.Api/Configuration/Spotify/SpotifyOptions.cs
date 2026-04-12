namespace DotNetObd.Api.Configuration.Spotify;

public class SpotifyOptions
{
    public const string SectionName = "Spotify";

    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";
    public string RefreshToken { get; set; } = "";

    public string ApiBaseUrl { get; set; } = "https://api.spotify.com";
    public string AccountsBaseUrl { get; set; } = "https://accounts.spotify.com";
    public string Market { get; set; } = "from_token";
    public string RedirectUri { get; set; } = "";
    public int AuthStateTtlSeconds { get; set; } = 300;

    public string[] Scopes { get; set; } =
    [
        "playlist-read-private",
        "playlist-read-collaborative",
        "user-read-playback-state",
        "user-modify-playback-state"
    ];
}

