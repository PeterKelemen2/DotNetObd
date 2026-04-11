import axios from 'axios'

const client = axios.create({
    baseURL: import.meta.env.VITE_API_BASE_URL,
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
