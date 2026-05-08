import { computed, ref } from 'vue'
import { getDashboardSnapshot, getHealth } from '@/services/apiService'

const STATUS_BADGE = {
  connected: 'badge bg-success',
  connecting: 'badge bg-warning text-dark',
  reconnecting: 'badge bg-danger',
  simulating: 'badge bg-info text-dark'
}

const STREAM_BASE_URL = (import.meta.env.VITE_API_BASE_URL || 'http://localhost:5217').replace(/\/$/, '')

function coerceSnapshot(raw) {
  return {
    connectionStatus: raw?.connectionStatus ?? 'Connecting',
    timestampMs: Number(raw?.timestampMs ?? 0),
    values: raw?.values ?? {}
  }
}

function numericOrNull(value) {
  return typeof value === 'number' && Number.isFinite(value) ? value : null
}

function getByPid(values, pidCode) {
  return numericOrNull(values?.[pidCode])
}

export function useObdSnapshot() {
  const snapshot = ref(coerceSnapshot())
  const isReconnecting = ref(false)

  let pollTimer = null
  let isPolling = false
  let snapshotIntervalMs = 100
  let healthIntervalMs = 1000

  // SSE state
  let eventSource = null
  let useStream = true
  let streamReconnectTimer = null

  function clearPollTimer() {
    if (pollTimer != null) {
      window.clearTimeout(pollTimer)
      pollTimer = null
    }
  }

  function clearStreamReconnectTimer() {
    if (streamReconnectTimer != null) {
      window.clearTimeout(streamReconnectTimer)
      streamReconnectTimer = null
    }
  }

  function closeEventSource() {
    if (eventSource != null) {
      try { eventSource.close() } catch { /* ignore */ }
      eventSource = null
    }
  }

  function openEventSource() {
    closeEventSource()
    if (!isPolling) return

    try {
      eventSource = new EventSource(`${STREAM_BASE_URL}/obd/stream`)
    } catch {
      // Browser doesn't support EventSource — fall back to polling.
      useStream = false
      void runPollingTick()
      return
    }

    eventSource.onmessage = (ev) => {
      if (!ev?.data) return
      try {
        const data = JSON.parse(ev.data)
        setSnapshot(data)
        if (isReconnecting.value) isReconnecting.value = false
      } catch {
        // malformed payload — ignore
      }
    }

    eventSource.onerror = () => {
      // Connection dropped (server restart, network blip). Mark reconnecting and retry.
      isReconnecting.value = true
      closeEventSource()
      clearStreamReconnectTimer()
      streamReconnectTimer = window.setTimeout(() => {
        if (!isPolling) return
        openEventSource()
      }, healthIntervalMs)
    }
  }

  function scheduleNextTick(delayMs) {
    clearPollTimer()
    pollTimer = window.setTimeout(runPollingTick, delayMs)
  }

  async function runPollingTick() {
    if (!isPolling || useStream) return

    if (isReconnecting.value) {
      try {
        const statusCode = await getHealth()
        if (statusCode === 200) {
          isReconnecting.value = false
          await refresh()
          scheduleNextTick(snapshotIntervalMs)
          return
        }
      } catch {
        // Still down: keep probing /health.
      }

      scheduleNextTick(healthIntervalMs)
      return
    }

    try {
      await refresh()
      scheduleNextTick(snapshotIntervalMs)
    } catch {
      // Backend is down: switch to reconnect mode and probe health.
      isReconnecting.value = true
      scheduleNextTick(healthIntervalMs)
    }
  }

  function startAutoPolling(options = {}) {
    snapshotIntervalMs = options.snapshotIntervalMs ?? 100
    healthIntervalMs = options.healthIntervalMs ?? 1000
    useStream = options.useStream !== false && typeof window !== 'undefined' && 'EventSource' in window

    if (isPolling) return
    isPolling = true

    if (useStream) {
      openEventSource()
    } else {
      void runPollingTick()
    }
  }

  function stopAutoPolling() {
    isPolling = false
    clearPollTimer()
    clearStreamReconnectTimer()
    closeEventSource()
  }

  function setSnapshot(raw) {
    snapshot.value = coerceSnapshot(raw)
  }

  async function refresh() {
    const data = await getDashboardSnapshot()
    setSnapshot(data)
    return data
  }

  const statusText = computed(() =>
    isReconnecting.value ? 'Reconnecting' : snapshot.value.connectionStatus)

  const statusBadgeClass = computed(() => {
    const key = String(statusText.value).toLowerCase()
    return STATUS_BADGE[key] ?? 'badge bg-secondary'
  })

  const timestampLabel = computed(() => `${snapshot.value.timestampMs} ms`)

  const rows = computed(() =>
    Object.entries(snapshot.value.values)
      .map(([pid, rawValue]) => ({ pid, value: numericOrNull(rawValue) }))
      .sort((a, b) => a.pid.localeCompare(b.pid)))

  // PID-code map only.
  const rpm = computed(() => getByPid(snapshot.value.values, '0C'))
  const speed = computed(() => getByPid(snapshot.value.values, '0D'))
  const coolant = computed(() => getByPid(snapshot.value.values, '05'))
  const intakeTemp = computed(() => getByPid(snapshot.value.values, '0F'))
  const maf = computed(() => getByPid(snapshot.value.values, '10'))
  const throttle = computed(() => getByPid(snapshot.value.values, '11'))
  const engLoad = computed(() => getByPid(snapshot.value.values, '04'))
  const fuelLevel = computed(() => getByPid(snapshot.value.values, '2F'))

  return {
    snapshot,
    statusText,
    statusBadgeClass,
    timestampLabel,
    rows,
    rpm,
    speed,
    coolant,
    intakeTemp,
    throttle,
    maf,
    engLoad,
    fuelLevel,
    isReconnecting,
    setSnapshot,
    refresh,
    startAutoPolling,
    stopAutoPolling
  }
}
