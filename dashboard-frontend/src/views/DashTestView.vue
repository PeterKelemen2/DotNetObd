<script setup>
import { computed, onBeforeUnmount, onMounted, ref } from 'vue'
import { useObdSnapshot } from '@/composables/useObdSnapshot'
import { usePidRegistry } from '@/composables/usePidRegistry'
import RpmGauge from '@/components/dashboard/RpmGauge.vue'
import SpeedGauge from '@/components/dashboard/SpeedGauge.vue'
import ThrottleGauge from '@/components/dashboard/ThrottleGauge.vue'
import CoolantGauge from '@/components/dashboard/CoolantGauge.vue'
import StarfieldBackground from '@/components/dashboard/StarfieldBackgroundGL.vue'
import ThrottleBarGauge from '@/components/dashboard/ThrottleBarGauge.vue'
import IntakeTempGauge from '@/components/dashboard/IntakeTempGauge.vue'
import MAFGauge from '@/components/dashboard/MAFGauge.vue'
import FuelLevelBarGauge from '@/components/dashboard/FuelLevelBarGauge.vue'

const gaugeSize = 500
const gaugeSizeSmall = 235
const pollIntervalMs = 100

const minClusterScale = 0.55
const rootPaddingPx = 24
const overlayGapPx = 16
const topPaddingPx = 16

const dashRootRef = ref(null)
const gaugeClusterRef = ref(null)
const dataOverlayRef = ref(null)
const clusterScale = ref(1)

let resizeObserver = null
let scaleFrameHandle = null

const {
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
  startAutoPolling,
  stopAutoPolling,
} = useObdSnapshot()

const { ensureLoaded: loadPidRegistry, getPidMeta, getPidUnit } = usePidRegistry()

// Raw values from the backend snapshot.
const targetRpm = computed(() => rpm.value ?? 0)
const targetSpeed = computed(() => speed.value ?? 0)
const targetCoolant = computed(() => coolant.value ?? 0)
const targetIntakeTemp = computed(() => intakeTemp.value ?? 0)
const targetThrottle = computed(() => throttle.value ?? 0)
const targetMaf = computed(() => maf.value ?? 0)
const targetEngLoad = computed(() => engLoad.value ?? 0)
const targetFuelLevel = computed(() => fuelLevel.value ?? 0)

// Smoothed values actually fed into gauges/labels.
const liveRpm = ref(0)
const liveSpeed = ref(0)
const liveCoolant = ref(0)
const liveIntakeTemp = ref(0)
const liveThrottle = ref(0)
const liveMaf = ref(0)
const liveEngLoad = ref(0)
const liveFuelLevel = ref(0)

const rpmUnit = computed(() => getPidUnit('0C'))
const speedUnit = computed(() => getPidUnit('0D'))
const coolantUnit = computed(() => getPidUnit('05'))
const intakeTempUnit = computed(() => getPidUnit('0F'))
const throttleUnit = computed(() => getPidUnit('11'))
const mafUnit = computed(() => getPidUnit('10'))
const engLoadUnit = computed(() => getPidUnit('04'))
const fuelLevelUnit = computed(() => getPidUnit('2F'))

const rpmFormatHint = computed(() => getPidMeta('0C')?.formatHint ?? 'Integer')
const speedFormatHint = computed(() => getPidMeta('0D')?.formatHint ?? 'Integer')
const coolantFormatHint = computed(() => getPidMeta('05')?.formatHint ?? 'Integer')
const intakeTempFormatHint = computed(() => getPidMeta('0F')?.formatHint ?? 'Integer')
const throttleFormatHint = computed(() => getPidMeta('11')?.formatHint ?? 'Percent')
const mafFormatHint = computed(() => getPidMeta('10')?.formatHint ?? 'TwoDecimals')
const fuelLevelFormatHint = computed(() => getPidMeta('2F')?.formatHint ?? 'Percent')

let animationHandle = null
let lastFrameTs = 0

function recalculateClusterScale() {
  if (!dashRootRef.value || !gaugeClusterRef.value) return

  const rootRect = dashRootRef.value.getBoundingClientRect()
  const clusterRect = gaugeClusterRef.value.getBoundingClientRect()
  const overlayRect = dataOverlayRef.value?.getBoundingClientRect() ?? null

  if (clusterRect.width <= 0 || clusterRect.height <= 0) return

  const currentScale = Math.max(clusterScale.value, 0.0001)
  const baseClusterWidth = clusterRect.width / currentScale
  const baseClusterHeight = clusterRect.height / currentScale

  const overlayReserve = overlayRect ? overlayRect.height + overlayGapPx : 0
  const availableWidth = Math.max(1, rootRect.width - rootPaddingPx * 2)
  const availableHeight = Math.max(1, rootRect.height - topPaddingPx - overlayReserve)

  const nextScale = Math.min(1, availableWidth / baseClusterWidth, availableHeight / baseClusterHeight)
  clusterScale.value = Math.max(minClusterScale, nextScale)
}

function scheduleClusterScaleRecalc() {
  if (scaleFrameHandle != null) return

  scaleFrameHandle = window.requestAnimationFrame(() => {
    scaleFrameHandle = null
    recalculateClusterScale()
  })
}

function smoothTowards(current, target, dtMs, tauMs = 60) {
  if (tauMs <= 0) return target
  const alpha = 1 - Math.exp(-dtMs / tauMs)
  return current + (target - current) * alpha
}

function animationTick(ts) {
  const dt = lastFrameTs > 0 ? Math.min(50, ts - lastFrameTs) : 16
  lastFrameTs = ts

  // Fast-changing signals: minimal smoothing so the gauge tracks the data tightly.
  liveRpm.value = smoothTowards(liveRpm.value, targetRpm.value, dt, 40)
  liveSpeed.value = smoothTowards(liveSpeed.value, targetSpeed.value, dt, 50)
  liveThrottle.value = smoothTowards(liveThrottle.value, targetThrottle.value, dt, 40)
  liveMaf.value = smoothTowards(liveMaf.value, targetMaf.value, dt, 50)
  liveEngLoad.value = smoothTowards(liveEngLoad.value, targetEngLoad.value, dt, 50)

  // Slow-changing signals: a touch more smoothing is fine.
  liveCoolant.value = smoothTowards(liveCoolant.value, targetCoolant.value, dt, 120)
  liveIntakeTemp.value = smoothTowards(liveIntakeTemp.value, targetIntakeTemp.value, dt, 120)
  liveFuelLevel.value = smoothTowards(liveFuelLevel.value, targetFuelLevel.value, dt, 200)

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

  window.addEventListener('resize', scheduleClusterScaleRecalc)
  window.visualViewport?.addEventListener('resize', scheduleClusterScaleRecalc)

  resizeObserver = new ResizeObserver(scheduleClusterScaleRecalc)
  if (dashRootRef.value) resizeObserver.observe(dashRootRef.value)
  if (gaugeClusterRef.value) resizeObserver.observe(gaugeClusterRef.value)
  if (dataOverlayRef.value) resizeObserver.observe(dataOverlayRef.value)

  scheduleClusterScaleRecalc()
})

onBeforeUnmount(() => {
  stopAutoPolling()

  if (animationHandle != null) {
    window.cancelAnimationFrame(animationHandle)
    animationHandle = null
  }

  if (scaleFrameHandle != null) {
    window.cancelAnimationFrame(scaleFrameHandle)
    scaleFrameHandle = null
  }

  window.removeEventListener('resize', scheduleClusterScaleRecalc)
  window.visualViewport?.removeEventListener('resize', scheduleClusterScaleRecalc)

  if (resizeObserver != null) {
    resizeObserver.disconnect()
    resizeObserver = null
  }
})

/**
 * Fan-curve control points: [speed km/h, warp 0-100]
 * Near-zero output at city speeds, steep ramp on the motorway - same idea
 * as a fan controller that only spins up meaningfully under load.
 */
const WARP_CURVE = [
  [10, 1],
  [30, 40],
  [90, 70],
  [130, 80],
  [180, 90],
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
  <div ref="dashRootRef" class="dash-root">
    <StarfieldBackground :interactive-speed="warpSpeed" :star-count="200" />

    <div class="flex items-center justify-center h-full">
      <div
        ref="gaugeClusterRef"
        class="gauge-cluster"
        :style="{ transform: `scale(${clusterScale})` }"
      >
        <div class="flex flex-col gap-4">
          <IntakeTempGauge
            :value="liveIntakeTemp"
            :size="gaugeSizeSmall"
            :show-border="true"
            :format-hint="intakeTempFormatHint"
          />
          <CoolantGauge
            :value="liveCoolant"
            :size="gaugeSizeSmall"
            :show-border="true"
            :format-hint="coolantFormatHint"
          />
        </div>

        <div class="flex flex-col items-center gap-4">
          <ThrottleBarGauge :value="liveThrottle" :format-hint="throttleFormatHint" />
          <RpmGauge
            :value="liveRpm"
            :size="gaugeSize"
            :show-border="true"
            :format-hint="rpmFormatHint"
          />
        </div>

        <div class="flex flex-col items-center gap-4">
          <FuelLevelBarGauge :value="liveFuelLevel" :format-hint="fuelLevelFormatHint" />
          <SpeedGauge
            :value="liveSpeed"
            :size="gaugeSize"
            :show-border="true"
            :format-hint="speedFormatHint"
          />
        </div>

        <div class="flex flex-col gap-4">
          <MAFGauge
            :value="liveMaf"
            :size="gaugeSizeSmall"
            :show-border="true"
            :format-hint="mafFormatHint"
          />
          <ThrottleGauge
            :value="liveThrottle"
            :size="gaugeSizeSmall"
            :show-border="true"
            :format-hint="throttleFormatHint"
          />
        </div>
      </div>
    </div>

    <div ref="dataOverlayRef" class="data-overlay">
      <div class="status-line">
        <span class="status-pill" :class="statusBadgeClass">{{ statusText }}</span>
        <span class="timestamp">{{ timestampLabel }}</span>
      </div>
      <div class="grid grid-cols-2 gap-4 mt-1">
        <div class="flex flex-col gap-1">
          <label class="speed-label">Warp: {{ warpSpeed.toFixed(1) }}</label>
          <label class="speed-label">Coolant: {{ liveCoolant.toFixed(1) }} {{ coolantUnit }}</label>
          <label class="speed-label">Intake Temp: {{ liveIntakeTemp.toFixed(1) }} {{ intakeTempUnit }}</label>
          <label class="speed-label">RPM: {{ liveRpm.toFixed(0) }} {{ rpmUnit }}</label>
          <label class="speed-label">Speed: {{ liveSpeed.toFixed(1) }} {{ speedUnit }}</label>
        </div>
        <div class="flex flex-col gap-1">
          <label class="speed-label">Throttle: {{ liveThrottle.toFixed(1) }} {{ throttleUnit }}</label>
          <label class="speed-label">MAF: {{ liveMaf.toFixed(1) }} {{ mafUnit }}</label>
          <label class="speed-label">Engine Load: {{ liveEngLoad.toFixed(1) }} {{ engLoadUnit }}</label>
          <label class="speed-label">Fuel Level: {{ liveFuelLevel.toFixed(1) }} {{ fuelLevelUnit }}</label>
          <label class="speed-label">PIDs in snapshot: {{ rows.length }}</label>
        </div>
      </div>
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
  transform-origin: center center;
  transition: transform 120ms ease-out;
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

