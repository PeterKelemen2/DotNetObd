import { computed, ref } from 'vue'
import { getPidRegistry } from '@/services/apiService'

let registryPromise = null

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

async function loadRegistryMap() {
  if (registryPromise == null) {
    registryPromise = getPidRegistry()
      .then(list => {
        const entries = list.map(item => [item.code, item])
        return Object.fromEntries(entries)
      })
      .catch(() => {
        registryPromise = null
        return {}
      })
  }

  return registryPromise
}

export function usePidRegistry() {
  const byCode = ref({})

  async function ensureLoaded() {
    if (Object.keys(byCode.value).length > 0) return byCode.value

    byCode.value = await loadRegistryMap()
    return byCode.value
  }

  function getPidMeta(pidCode) {
    return byCode.value?.[pidCode] ?? null
  }

  function getPidUnit(pidCode) {
    return getPidMeta(pidCode)?.unit ?? ''
  }

  function formatValueForPid(pidCode, value) {
    const formatHint = getPidMeta(pidCode)?.formatHint ?? 'Default'
    return formatPidValue(value, formatHint)
  }

  const all = computed(() => Object.values(byCode.value))

  return {
    byCode,
    all,
    ensureLoaded,
    getPidMeta,
    getPidUnit,
    formatValueForPid,
  }
}

