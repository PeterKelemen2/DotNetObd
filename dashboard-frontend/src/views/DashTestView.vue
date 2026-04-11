<script setup>
import { computed, onBeforeUnmount, onMounted } from 'vue'
import { useObdSnapshot } from '@/composables/useObdSnapshot'
import { usePidRegistry } from '@/composables/usePidRegistry'
import RpmGauge from '@/components/dashboard/RpmGauge.vue'
import SpeedGauge from '@/components/dashboard/SpeedGauge.vue'
import ThrottleGauge from '@/components/dashboard/ThrottleGauge.vue'
import CoolantGauge from '@/components/dashboard/CoolantGauge.vue'
import StarfieldBackground from '@/components/dashboard/StarfieldBackgroundGL.vue'

const gaugeSize = 500
const gaugeSizeSmall = 300
const pollIntervalMs = 100

const {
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
  startAutoPolling,
  stopAutoPolling,
} = useObdSnapshot()

const { ensureLoaded: loadPidRegistry, getPidUnit } = usePidRegistry()

const liveRpm = computed(() => rpm.value ?? 0)
const liveSpeed = computed(() => speed.value ?? 0)
const liveCoolant = computed(() => coolant.value ?? 0)
const liveThrottle = computed(() => throttle.value ?? 0)
const liveMaf = computed(() => maf.value ?? 0)
const liveEngLoad = computed(() => engLoad.value ?? 0)

const rpmUnit = computed(() => getPidUnit('0C'))
const speedUnit = computed(() => getPidUnit('0D'))
const coolantUnit = computed(() => getPidUnit('05'))
const throttleUnit = computed(() => getPidUnit('11'))
const mafUnit = computed(() => getPidUnit('10'))
const engLoadUnit = computed(() => getPidUnit('04'))

onMounted(async () => {
  await loadPidRegistry()
  startAutoPolling({
    snapshotIntervalMs: pollIntervalMs,
    healthIntervalMs: 1000,
  })
})

onBeforeUnmount(() => {
  stopAutoPolling()
})

/**
 * Fan-curve control points: [speed km/h, warp 0-100]
 * Near-zero output at city speeds, steep ramp on the motorway - same idea
 * as a fan controller that only spins up meaningfully under load.
 */
const WARP_CURVE = [
  [10, 1],
  [40, 5],
  [90, 12],
  [130, 38],
  [180, 72],
  [220, 100],
]

/**
 * Maps live speed through the fan curve using piecewise smoothstep
 * interpolation - no sharp kinks, smooth ease-in/out between segments.
 */
const warpSpeed = computed(() => {
  const s = liveSpeed.value
  if (s <= WARP_CURVE[0][0]) return WARP_CURVE[0][1]
  const last = WARP_CURVE[WARP_CURVE.length - 1]
  if (s >= last[0]) return last[1]

  for (let i = 1; i < WARP_CURVE.length; i++) {
    const [x1, y1] = WARP_CURVE[i - 1]
    const [x2, y2] = WARP_CURVE[i]
    if (s <= x2) {
      const t = (s - x1) / (x2 - x1)
      const smooth = t * t * (3 - 2 * t)
      return y1 + smooth * (y2 - y1)
    }
  }
  return last[1]
})
</script>

<template>
  <div class="dash-root">
    <StarfieldBackground :interactive-speed="warpSpeed" :star-count="200" />

    <div class="flex items-center justify-center h-full">
      <div class="gauge-cluster">
        <CoolantGauge :value="liveCoolant" :size="gaugeSizeSmall" :show-border="true" />
        <RpmGauge :value="liveRpm" :size="gaugeSize" :show-border="true" />
        <SpeedGauge :value="liveSpeed" :size="gaugeSize" :show-border="true" />
        <ThrottleGauge :value="liveThrottle" :size="gaugeSizeSmall" :show-border="true" />
      </div>
    </div>

    <div class="data-overlay">
      <div class="status-line">
        <span class="status-pill" :class="statusBadgeClass">{{ statusText }}</span>
        <span class="timestamp">{{ timestampLabel }}</span>
      </div>
      <label class="speed-label">Warp: {{ warpSpeed.toFixed(1) }}</label>
      <label class="speed-label">Coolant: {{ liveCoolant.toFixed(1) }} {{ coolantUnit }}</label>
      <label class="speed-label">RPM: {{ liveRpm.toFixed(0) }} {{ rpmUnit }}</label>
      <label class="speed-label">Speed: {{ liveSpeed.toFixed(1) }} {{ speedUnit }}</label>
      <label class="speed-label">Throttle: {{ liveThrottle.toFixed(1) }} {{ throttleUnit }}</label>
      <label class="speed-label">MAF: {{ liveMaf.toFixed(1) }} {{ mafUnit }}</label>
      <label class="speed-label">Engine Load: {{ liveEngLoad.toFixed(1) }} {{ engLoadUnit }}</label>
      <label class="speed-label">PIDs in snapshot: {{ rows.length }}</label>
    </div>
  </div>
</template>

<style scoped>
.dash-root {
  position: relative;
  width: 100%;
  height: 100%;
  overflow: hidden;
  background: #05060f;
}

.gauge-cluster {
  position: relative;
  z-index: 1;
  display: flex;
  align-items: flex-end;
  gap: 1.5rem;
}

.data-overlay {
  position: absolute;
  bottom: 1.5rem;
  left: 50%;
  transform: translateX(-50%);
  z-index: 2;
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 0.35rem;
  padding: 0.75rem 1rem;
  border-radius: 12px;
  background: rgba(5, 6, 15, 0.55);
  backdrop-filter: blur(4px);
}

.status-line {
  display: flex;
  align-items: center;
  gap: 0.75rem;
}

.status-pill {
  font-size: 0.8rem;
  letter-spacing: 0.03em;
}

.timestamp {
  color: #94a3b8;
  font-family: 'Barlow', 'Rajdhani', monospace;
  font-size: 0.8rem;
}

.speed-label {
  color: #94a3b8;
  font-family: 'Barlow', 'Rajdhani', monospace;
  font-size: 0.8rem;
  letter-spacing: 0.06em;
  user-select: none;
}
</style>

