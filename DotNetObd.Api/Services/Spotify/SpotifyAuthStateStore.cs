using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace DotNetObd.Api.Services.Spotify;

public class SpotifyAuthStateStore
{
    private readonly ConcurrentDictionary<string, DateTimeOffset> _states = new(StringComparer.Ordinal);

    public string CreateState(TimeSpan ttl)
    {
        PruneExpired();

        Span<byte> bytes = stackalloc byte[32];
        RandomNumberGenerator.Fill(bytes);
        var state = Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

        _states[state] = DateTimeOffset.UtcNow.Add(ttl);
        return state;
    }

    public bool TryConsumeState(string state)
    {
        if (!_states.TryRemove(state, out var expiresAt))
            return false;

        return expiresAt > DateTimeOffset.UtcNow;
    }

    private void PruneExpired()
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var kvp in _states)
        {
            if (kvp.Value <= now)
                _states.TryRemove(kvp.Key, out _);
        }
    }
}

