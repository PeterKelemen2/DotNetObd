import { computed, ref } from 'vue'
import { getDashboardSnapshot } from '@/services/apiService'

const STATUS_BADGE = {
    connected: 'badge bg-success',
    connecting: 'badge bg-warning text-dark',
    reconnecting: 'badge bg-danger',
    simulating: 'badge bg-info text-dark'
}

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
    return numericOrNull(values?.[pidCode]?.value)
}

function getByName(values, nameMatcher) {
    for (const entry of Object.values(values ?? {})) {
        if (nameMatcher.test(entry?.name ?? ''))
            return numericOrNull(entry?.value)
    }
    return null
}

export function useObdSnapshot() {
    const snapshot = ref(coerceSnapshot())

    function setSnapshot(raw) {
        snapshot.value = coerceSnapshot(raw)
    }

    async function refresh() {
        const data = await getDashboardSnapshot()
        setSnapshot(data)
        return data
    }

    const statusText = computed(() => snapshot.value.connectionStatus)

    const statusBadgeClass = computed(() => {
        const key = String(snapshot.value.connectionStatus).toLowerCase()
        return STATUS_BADGE[key] ?? 'badge bg-secondary'
    })

    const timestampLabel = computed(() => `${snapshot.value.timestampMs} ms`)

    const rows = computed(() =>
        Object.entries(snapshot.value.values)
            .map(([pid, val]) => ({
                pid,
                name: val?.name ?? pid,
                value: numericOrNull(val?.value),
                displayValue: numericOrNull(val?.value) != null
                    ? numericOrNull(val?.value).toFixed(2)
                    : 'N/A'
            }))
            .sort((a, b) => a.pid.localeCompare(b.pid)))

    // Prefer canonical OBD PID codes, then fall back to fuzzy name matching.
    const rpm = computed(() => getByPid(snapshot.value.values, '0C') ?? getByName(snapshot.value.values, /rpm/i))
    const speed = computed(() => getByPid(snapshot.value.values, '0D') ?? getByName(snapshot.value.values, /speed/i))
    const coolant = computed(() =>
        getByPid(snapshot.value.values, '05')
        ?? getByName(snapshot.value.values, /coolant|engine coolant/i))
    const throttle = computed(() => getByPid(snapshot.value.values, '11') ?? getByName(snapshot.value.values, /throttle/i))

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
        setSnapshot,
        refresh
    }
}

