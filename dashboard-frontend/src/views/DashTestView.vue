<script setup>
import { ref } from "vue";
import RpmGauge        from "@/components/dashboard/RpmGauge.vue";
import SpeedGauge      from "@/components/dashboard/SpeedGauge.vue";
import ThrottleGauge   from "@/components/dashboard/ThrottleGauge.vue";
import CoolantGauge    from "@/components/dashboard/CoolantGauge.vue";
import StarfieldBackground from "@/components/dashboard/StarfieldBackground.vue";

const gaugeSize      = 500
const gaugeSizeSmall = 300

const interactiveRpm      = ref(2000)
const interactiveSpeed    = ref(30)
const interactiveCoolant  = ref(30)
const interactiveThrottle = ref(30)

/** Controls how fast the starfield moves — bound to the speed slider below. */
const warpSpeed = ref(50)
</script>

<template>
  <!-- Outer wrapper must be positioned so the canvas can fill it with inset:0 -->
  <div class="dash-root">

    <!-- ── Starfield layer (sits behind everything) ── -->
    <StarfieldBackground :interactive-speed="warpSpeed" />

    <!-- ── Gauge cluster ── -->
    <div class="flex items-center justify-center h-full">
      <div class="gauge-cluster">
        <CoolantGauge  :value="interactiveCoolant"  :size="gaugeSizeSmall" :show-border="true" />
        <RpmGauge      :value="interactiveRpm"       :size="gaugeSize"      :show-border="true" />
        <SpeedGauge    :value="interactiveSpeed"     :size="gaugeSize"      :show-border="true" />
        <ThrottleGauge :value="interactiveThrottle"  :size="gaugeSizeSmall" :show-border="true" />
      </div>
    </div>

    <!-- ── Warp-speed control (dev helper) ── -->
    <div class="speed-control">
      <label class="speed-label">Warp speed: {{ warpSpeed }}</label>
      <input
          type="range"
          min="0"
          max="100"
          step="1"
          v-model.number="warpSpeed"
          class="speed-slider"
      />
      
      <label class="speed-label">Coolant temp: {{ interactiveCoolant }}</label>
      <input
          type="range"
          min="0"
          max="180"
          step="1"
          v-model.number="interactiveCoolant"
          class="speed-slider"
      />

      <label class="speed-label">RPM: {{ interactiveRpm }}</label>
      <input
          type="range"
          min="0"
          max="7000"
          step="5"
          v-model.number="interactiveRpm"
          class="speed-slider"
      />

      <label class="speed-label">Speed: {{ interactiveSpeed }}</label>
      <input
          type="range"
          min="0"
          max="220"
          step="5"
          v-model.number="interactiveSpeed"
          class="speed-slider"
      />

      <label class="speed-label">Speed: {{ interactiveThrottle }}</label>
      <input
          type="range"
          min="0"
          max="100"
          step="5"
          v-model.number="interactiveThrottle"
          class="speed-slider"
      />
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