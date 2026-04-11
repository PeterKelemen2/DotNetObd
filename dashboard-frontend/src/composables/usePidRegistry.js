import { computed, ref } from 'vue'
import { getPidRegistry } from '@/services/apiService'
import { formatByHint } from '@/utils/formatByHint'

let registryPromise = null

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

  function formatValueForPid(pidCode, value, options) {
    const formatHint = getPidMeta(pidCode)?.formatHint ?? 'Default'
    return formatByHint(value, formatHint, options)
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
