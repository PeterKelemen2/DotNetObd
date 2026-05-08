import axios from 'axios'

const client = axios.create({
    baseURL: import.meta.env.VITE_API_BASE_URL || 'http://localhost:5217',
    headers: { 'Content-Type': 'application/json' }
})

// GET /obd/snapshot
// Returns: { connectionStatus, timestampMs, values: { [pidCode]: number|null } }
export function getDashboardSnapshot() {
    return client.get('/obd/snapshot').then(r => r.data)
}

// Backward-compatible alias.
export function getSnapshot() {
    return getDashboardSnapshot()
}

// GET /health
// Returns 200 when backend is reachable.
export function getHealth() {
    return client.get('/health').then(r => r.status)
}

// GET /obd/status
// Returns: { connectionStatus, lastConnectedAt }
export function getStatus() {
    return client.get('/obd/status').then(r => r.data)
}

// GET /api/schedule
// Returns: { schedule: { groups, triggers }, pids }
export function getSchedule() {
    return client.get('/api/schedule').then(r => r.data)
}

// GET /api/schedule (metadata-only convenience)
// Returns: [{ code, name, unit, formatHint, isCalculated, dependencyCodes }]
export function getPidRegistry() {
    return getSchedule().then(data => data?.pids ?? [])
}

// POST /api/schedule
// Body: { groups: [{ intervalMs, pids }], triggers: [{ watchedPid, deltaThreshold, direction, durationMs, affectedPids }] }
export function saveSchedule(scheduleDocument) {
    return client.post('/api/schedule', scheduleDocument).then(r => r.data)
}

// GET /api/settings
// Returns: { serialPort, baudRate }
export function getSettings() {
    return client.get('/api/settings').then(r => r.data)
}

// POST /api/settings
// Body: { serialPort, baudRate }
export function saveSettings(serialPort, baudRate) {
    return client.post('/api/settings', { serialPort, baudRate }).then(r => r.data)
}

const spotifyBase = '/api/spotify'

// GET /api/spotify/auth/start
// Returns a backend URL that redirects to Spotify auth.
export function getSpotifyAuthStartUrl() {
    const base = client.defaults.baseURL?.replace(/\/$/, '') ?? ''
    return `${base}${spotifyBase}/auth/start`
}

// GET /api/spotify/auth/callback?code=...&state=...
// Returns: { message, refreshTokenReceived, refreshToken }
export function completeSpotifyAuthCallback(code, state) {
    return client.get(`${spotifyBase}/auth/callback`, { params: { code, state } }).then(r => r.data)
}

// GET /api/spotify/playlists?limit&offset
// Returns: { limit, offset, total, next, previous, items }
export function getSpotifyPlaylists(limit = 50, offset = 0) {
    return client.get(`${spotifyBase}/playlists`, { params: { limit, offset } }).then(r => r.data)
}

// GET /api/spotify/playlists/{playlistId}/tracks?limit&offset
// Returns: { limit, offset, total, next, previous, items }
export function getSpotifyPlaylistTracks(playlistId, limit = 50, offset = 0) {
    return client.get(`${spotifyBase}/playlists/${encodeURIComponent(playlistId)}/tracks`, {
        params: { limit, offset }
    }).then(r => r.data)
}

// GET /api/spotify/playback/current
// Returns: { isPlaying, trackId, songName, albumName, artistNames, imageUrl, durationMs, progressMs }
export function getSpotifyCurrentPlayback() {
    return client.get(`${spotifyBase}/playback/current`).then(r => r.data)
}

// POST /api/spotify/playback/next
// Body: { deviceId? }
export function spotifyNext(deviceId = null) {
    return client.post(`${spotifyBase}/playback/next`, { deviceId }).then(r => r.data)
}

// POST /api/spotify/playback/previous
// Body: { deviceId? }
export function spotifyPrevious(deviceId = null) {
    return client.post(`${spotifyBase}/playback/previous`, { deviceId }).then(r => r.data)
}

// POST /api/spotify/playback/play
// Body: { deviceId?, contextUri?, offsetPosition?, uris? }
export function spotifyPlay(options = {}) {
    const {
        deviceId = null,
        contextUri = null,
        offsetPosition = null,
        uris = null
    } = options

    return client.post(`${spotifyBase}/playback/play`, {
        deviceId,
        contextUri,
        offsetPosition,
        uris
    }).then(r => r.data)
}

// POST /api/spotify/playback/pause
// Body: { deviceId? }
export function spotifyPause(deviceId = null) {
    return client.post(`${spotifyBase}/playback/pause`, { deviceId }).then(r => r.data)
}

// POST /api/spotify/playback/shuffle
// Body: { state, deviceId? }
export function setSpotifyShuffle(state, deviceId = null) {
    return client.post(`${spotifyBase}/playback/shuffle`, { state, deviceId }).then(r => r.data)
}

// POST /api/spotify/playback/repeat
// Body: { state: off|context|track, deviceId? }
export function setSpotifyRepeat(state, deviceId = null) {
    return client.post(`${spotifyBase}/playback/repeat`, { state, deviceId }).then(r => r.data)
}

