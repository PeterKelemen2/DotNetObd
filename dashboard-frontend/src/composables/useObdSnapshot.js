import { computed, ref } from 'vue'
import { getDashboardSnapshot, getHealth, getPidRegistry } from '@/services/apiService'

const STATUS_BADGE = {
    connected: 'badge bg-success',
    connecting: 'badge bg-warning text-dark',
    reconnecting: 'badge bg-danger',
    simulating: 'badge bg-info text-dark'
}

let pidRegistryPromise = null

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

function formatPidValue(value, formatHint) {
    if (value == null) return 'N/A'

    switch (formatHint) {
        case 'Integer':
            return Math.round(value).toString()
        case 'OneDecimal':
            return value.toFixed(1)
        case 'TwoDecimals':
            return value.toFixed(2)
        case 'Percent':
            return `${value.toFixed(1)}%`
        default:
            return value.toFixed(2)
    }
}

async function loadPidRegistryMap() {
    if (pidRegistryPromise == null) {
        pidRegistryPromise = getPidRegistry()
            .then(list => {
                const entries = list.map(item => [item.code, item])
                return Object.fromEntries(entries)
            })
            .catch(() => {
                pidRegistryPromise = null
                return {}
            })
    }

    return pidRegistryPromise
}

export function useObdSnapshot() {
    const snapshot = ref(coerceSnapshot())
    const pidMetaByCode = ref({})
    const isReconnecting = ref(false)

    let pollTimer = null
    let isPolling = false
    let snapshotIntervalMs = 100
    let healthIntervalMs = 1000

    function clearPollTimer() {
        if (pollTimer != null) {
            window.clearTimeout(pollTimer)
            pollTimer = null
        }
    }

    function scheduleNextTick(delayMs) {
        clearPollTimer()
        pollTimer = window.setTimeout(runPollingTick, delayMs)
    }

    async function runPollingTick() {
        if (!isPolling) return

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

        if (isPolling) return
        isPolling = true
        void runPollingTick()
    }

    function stopAutoPolling() {
        isPolling = false
        clearPollTimer()
    }

    function setSnapshot(raw) {
        snapshot.value = coerceSnapshot(raw)
    }

    async function refresh() {
        if (Object.keys(pidMetaByCode.value).length === 0)
            pidMetaByCode.value = await loadPidRegistryMap()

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
            .map(([pid, rawValue]) => {
                const meta = pidMetaByCode.value[pid]
                const numericValue = numericOrNull(rawValue)

                return {
                    pid,
                    name: meta?.name ?? pid,
                    unit: meta?.unit ?? '',
                    formatHint: meta?.formatHint ?? 'Default',
                    value: numericValue,
                    displayValue: formatPidValue(numericValue, meta?.formatHint)
                }
            })
            .sort((a, b) => a.pid.localeCompare(b.pid)))

    // PID-code map only.
    const rpm = computed(() => getByPid(snapshot.value.values, '0C'))
    const speed = computed(() => getByPid(snapshot.value.values, '0D'))
    const coolant = computed(() => getByPid(snapshot.value.values, '05'))
    const throttle = computed(() => getByPid(snapshot.value.values, '11'))
    const maf = computed(() => getByPid(snapshot.value.values, '10'))
    const engLoad = computed(() => getByPid(snapshot.value.values, '04'))

    function getPidMeta(pidCode) {
        return pidMetaByCode.value?.[pidCode] ?? null
    }

    function getPidUnit(pidCode) {
        return getPidMeta(pidCode)?.unit ?? ''
    }

    return {
        snapshot,
        statusText,
        statusBadgeClass,
        timestampLabel,
        rows,
        rpm,
        speed,
        coolant,
        throttle,
        maf,
        engLoad,
        isReconnecting,
        pidMetaByCode,
        getPidMeta,
        getPidUnit,
        setSnapshot,
        refresh,
        startAutoPolling,
        stopAutoPolling
    }
}
