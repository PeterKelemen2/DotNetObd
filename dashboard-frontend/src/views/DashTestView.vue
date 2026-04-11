<script setup>
import { computed, onBeforeUnmount, onMounted, ref } from 'vue'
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

const { ensureLoaded: loadPidRegistry, getPidMeta, getPidUnit } = usePidRegistry()

// Raw values from the backend snapshot.
const targetRpm = computed(() => rpm.value ?? 0)
const targetSpeed = computed(() => speed.value ?? 0)
const targetCoolant = computed(() => coolant.value ?? 0)
const targetThrottle = computed(() => throttle.value ?? 0)
const targetMaf = computed(() => maf.value ?? 0)
const targetEngLoad = computed(() => engLoad.value ?? 0)

// Smoothed values actually fed into gauges/labels.
const liveRpm = ref(0)
const liveSpeed = ref(0)
const liveCoolant = ref(0)
const liveThrottle = ref(0)
const liveMaf = ref(0)
const liveEngLoad = ref(0)

const rpmUnit = computed(() => getPidUnit('0C'))
const speedUnit = computed(() => getPidUnit('0D'))
const coolantUnit = computed(() => getPidUnit('05'))
const throttleUnit = computed(() => getPidUnit('11'))
const mafUnit = computed(() => getPidUnit('10'))
const engLoadUnit = computed(() => getPidUnit('04'))

const rpmFormatHint = computed(() => getPidMeta('0C')?.formatHint ?? 'Integer')
const speedFormatHint = computed(() => getPidMeta('0D')?.formatHint ?? 'Integer')
const coolantFormatHint = computed(() => getPidMeta('05')?.formatHint ?? 'Integer')
const throttleFormatHint = computed(() => getPidMeta('11')?.formatHint ?? 'Percent')

let animationHandle = null
let lastFrameTs = 0

function smoothTowards(current, target, dtMs, tauMs = 180) {
  const alpha = 1 - Math.exp(-dtMs / tauMs)
  return current + (target - current) * alpha
}

function animationTick(ts) {
  const dt = lastFrameTs > 0 ? Math.min(50, ts - lastFrameTs) : 16
  lastFrameTs = ts

  liveRpm.value = smoothTowards(liveRpm.value, targetRpm.value, dt)
  liveSpeed.value = smoothTowards(liveSpeed.value, targetSpeed.value, dt)
  liveCoolant.value = smoothTowards(liveCoolant.value, targetCoolant.value, dt)
  liveThrottle.value = smoothTowards(liveThrottle.value, targetThrottle.value, dt)
  liveMaf.value = smoothTowards(liveMaf.value, targetMaf.value, dt)
  liveEngLoad.value = smoothTowards(liveEngLoad.value, targetEngLoad.value, dt)

  animationHandle = window.requestAnimationFrame(animationTick)
}

onMounted(async () => {
  await loadPidRegistry()
  startAutoPolling({
    snapshotIntervalMs: pollIntervalMs,
    healthIntervalMs: 1000,
  })

  // Start smoothing loop after polling starts.
  animationHandle = window.requestAnimationFrame(animationTick)
})

onBeforeUnmount(() => {
  stopAutoPolling()

  if (animationHandle != null) {
    window.cancelAnimationFrame(animationHandle)
    animationHandle = null
  }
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
        <CoolantGauge
          :value="liveCoolant"
          :size="gaugeSizeSmall"
          :show-border="true"
          :format-hint="coolantFormatHint"
        />
        <RpmGauge
          :value="liveRpm"
          :size="gaugeSize"
          :show-border="true"
          :format-hint="rpmFormatHint"
        />
        <SpeedGauge
          :value="liveSpeed"
          :size="gaugeSize"
          :show-border="true"
          :format-hint="speedFormatHint"
        />
        <ThrottleGauge
          :value="liveThrottle"
          :size="gaugeSizeSmall"
          :show-border="true"
          :format-hint="throttleFormatHint"
        />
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

