<script setup>
import { ref, computed } from "vue";
import RpmGauge        from "@/components/dashboard/RpmGauge.vue";
import SpeedGauge      from "@/components/dashboard/SpeedGauge.vue";
import ThrottleGauge   from "@/components/dashboard/ThrottleGauge.vue";
import CoolantGauge    from "@/components/dashboard/CoolantGauge.vue";
import StarfieldBackground from "@/components/dashboard/StarfieldBackgroundGL.vue";

const gaugeSize      = 500
const gaugeSizeSmall = 300

const interactiveRpm      = ref(2000)
const interactiveSpeed    = ref(30)
const interactiveCoolant  = ref(30)
const interactiveThrottle = ref(30)

/**
 * Fan-curve control points: [speed km/h, warp 0–100]
 * Near-zero output at city speeds, steep ramp on the motorway — same idea
 * as a fan controller that only spins up meaningfully under load.
 */
const WARP_CURVE = [
  [ 10,   1],   // stopped — field is frozen
  [ 40,   5],   // city traffic — barely perceptible drift
  [ 90,  12],   // open road
  [130,  38],   // motorway cruise
  [180,  72],   // fast motorway
  [220, 100],   // top speed — full warp
]

/**
 * Maps interactiveSpeed through the fan curve using piecewise smoothstep
 * interpolation — no sharp kinks, smooth ease-in/out between segments.
 */
const warpSpeed = computed(() => {
  const s = interactiveSpeed.value
  if (s <= WARP_CURVE[0][0]) return WARP_CURVE[0][1]
  const last = WARP_CURVE[WARP_CURVE.length - 1]
  if (s >= last[0]) return last[1]

  for (let i = 1; i < WARP_CURVE.length; i++) {
    const [x1, y1] = WARP_CURVE[i - 1]
    const [x2, y2] = WARP_CURVE[i]
    if (s <= x2) {
      const t = (s - x1) / (x2 - x1)
      const smooth = t * t * (3 - 2 * t)   // smoothstep: ease in + out
      return y1 + smooth * (y2 - y1)
    }
  }
  return last[1]
})
</script>

<template>
  <!-- Outer wrapper must be positioned so the canvas can fill it with inset:0 -->
  <div class="dash-root">

    <!-- ── Starfield layer (sits behind everything) ── -->
    <StarfieldBackground :interactive-speed="warpSpeed" :star-count="200"/>

    <!-- ── Gauge cluster ── -->
    <div class="flex items-center justify-center h-full">
      <div class="gauge-cluster">
        <CoolantGauge  :value="interactiveCoolant"  :size="gaugeSizeSmall" :show-border="true" />
        <RpmGauge      :value="interactiveRpm"       :size="gaugeSize"      :show-border="true" />
        <SpeedGauge    :value="interactiveSpeed"     :size="gaugeSize"      :show-border="true" />
        <ThrottleGauge :value="interactiveThrottle"  :size="gaugeSizeSmall" :show-border="true" />
      </div>
    </div>

    <!-- ── Controls (dev helper) ── -->
    <div class="speed-control">
      <!-- Read-only: shows the mapped warp value so you can see the curve in action -->
      <label class="speed-label">Warp: {{ warpSpeed.toFixed(1) }}</label>

      <label class="speed-label">Coolant temp: {{ interactiveCoolant }}</label>
      <input type="range" min="0" max="180" step="1"
             v-model.number="interactiveCoolant" class="speed-slider" />

      <label class="speed-label">RPM: {{ interactiveRpm }}</label>
      <input type="range" min="0" max="7000" step="5"
             v-model.number="interactiveRpm" class="speed-slider" />

      <label class="speed-label">Speed: {{ interactiveSpeed }} km/h</label>
      <input type="range" min="0" max="220" step="5"
             v-model.number="interactiveSpeed" class="speed-slider" />

      <label class="speed-label">Throttle: {{ interactiveThrottle }}%</label>
      <input type="range" min="0" max="100" step="5"
             v-model.number="interactiveThrottle" class="speed-slider" />
    </div>

  </div>
</template>

<style scoped>
.dash-root {
  position: relative;
  width:    100%;
  height:   100%;
  overflow: hidden;
  background: #05060f;   /* matches the canvas background so edges never flash */
}

.gauge-cluster {
  position: relative;    /* above the canvas (z-index: 0) */
  z-index:  1;
  display:  flex;
  align-items: flex-end; /* bottom-align gauges of different heights */
  gap: 1.5rem;
}

/* ── Warp-speed slider ── */
.speed-control {
  position:   absolute;
  bottom:     1.5rem;
  left:       50%;
  transform:  translateX(-50%);
  z-index:    2;
  display:    flex;
  flex-direction: column;
  align-items: center;
  gap: 0.4rem;
}

.speed-label {
  color:       #94a3b8;
  font-family: 'Barlow', 'Rajdhani', monospace;
  font-size:   0.8rem;
  letter-spacing: 0.06em;
  user-select: none;
}

.speed-slider {
  width:  220px;
  accent-color: #3b82f6;
  cursor: pointer;
}
</style>