<script setup>
import { ref } from 'vue'
import {
  SVG_SIZE, CX, CY, R, TRACK_WIDTH, LABEL_FONT_SIZE, HUB_RADIUS, faceRadius,
} from './composables/gaugeConstants.js'
import { useGaugeMath }   from './composables/useGaugeMath.js'
import { useGaugeTicks }  from './composables/useGaugeTicks.js'
import { useGaugeNeedle } from './composables/useGaugeNeedle.js'

// ─── Props ────────────────────────────────────────────────────────────────────

const props = defineProps({
  value:            { type: Number, required: true },
  min:              { type: Number, default: 0 },
  max:              { type: Number, default: 7 },
  multiplier:       { type: Number, default: 1000 },
  needleColor:      { type: String, default: '#ff3b3b' },
  showBorder:       { type: Boolean, default: false },
  redlineThreshold: { type: Number, default: 6 },
  size:             { type: Number, default: 320 },
})

// ─── Unique instance ID ───────────────────────────────────────────────────────
// Prevents SVG filter/gradient ID collisions when multiple gauges are on the page.

const uid = ref(Math.random().toString(36).slice(2, 8))

// ─── Composables ─────────────────────────────────────────────────────────────

const {
  valueToAngle,
  formattedRpm,
  isInRedline,
  needleAngleDeg,
  fullArcPath,
  normalArcPath,
  redlineArcPath,
} = useGaugeMath(props)

const { ticks, minorTicks }                      = useGaugeTicks(props, valueToAngle)
const { needlePoints, needleBasePoints, needleShadowColor } = useGaugeNeedle(props)
</script>


<template>
  <div
      class="rpm-gauge-wrapper"
      :class="{ 'rpm-gauge--bordered': showBorder }"
      :style="{ width: size + 'px', height: size + 'px' }"
  >
    <svg
        :viewBox="`0 0 ${SVG_SIZE} ${SVG_SIZE}`"
        :width="size"
        :height="size"
        class="rpm-gauge-svg"
        aria-label="`RPM Gauge: ${displayValue} RPM`"
        role="img"
    >
      <defs>
        <!-- Needle drop shadow filter -->
        <filter :id="`needle-shadow-${uid}`" x="-50%" y="-50%" width="200%" height="200%">
          <feDropShadow
              dx="0"
              dy="0"
              stdDeviation="3"
              :flood-color="needleShadowColor"
              flood-opacity="0.7"
          />
        </filter>

        <!-- Normal arc gradient -->
        <linearGradient :id="`arc-gradient-normal-${uid}`" x1="0%" y1="0%" x2="100%" y2="0%">
          <stop offset="0%" stop-color="#334155" />
          <stop offset="100%" stop-color="#64748b" />
        </linearGradient>

        <!-- Redline arc gradient -->
        <linearGradient :id="`arc-gradient-red-${uid}`" x1="0%" y1="0%" x2="100%" y2="0%">
          <stop offset="0%" stop-color="#ef4444" />
          <stop offset="100%" stop-color="#ff2020" />
        </linearGradient>

        <!-- Redline glow filter -->
        <filter :id="`redline-glow-${uid}`" x="-20%" y="-20%" width="140%" height="140%">
          <feGaussianBlur stdDeviation="3" result="blur" />
          <feMerge>
            <feMergeNode in="blur" />
            <feMergeNode in="SourceGraphic" />
          </feMerge>
        </filter>

        <!-- Center radial gradient for depth -->
        <radialGradient :id="`face-gradient-${uid}`" cx="50%" cy="50%" r="50%">
          <stop offset="0%" stop-color="#1e293b" />
          <stop offset="100%" stop-color="#0f172a" />
        </radialGradient>

        <!-- Hub gradient -->
        <radialGradient :id="`hub-gradient-${uid}`" cx="40%" cy="35%" r="60%">
          <stop offset="0%" stop-color="#475569" />
          <stop offset="100%" stop-color="#1e293b" />
        </radialGradient>
      </defs>

      <!-- Gauge face background -->
      <circle
          :cx="CX"
          :cy="CY"
          :r="faceRadius"
          :fill="`url(#face-gradient-${uid})`"
          class="gauge-face"
      />

      <!-- ── Track: background arc (full arc, dimmed) ── -->
      <path
          :d="fullArcPath"
          fill="none"
          stroke="#1e3a5f"
          :stroke-width="TRACK_WIDTH"
          stroke-linecap="round"
          class="gauge-track"
      />

      <!-- ── Normal zone fill arc ── -->
      <path
          v-if="normalArcPath"
          :d="normalArcPath"
          fill="none"
          :stroke="`url(#arc-gradient-normal-${uid})`"
          :stroke-width="TRACK_WIDTH"
          stroke-linecap="round"
          class="gauge-arc-normal"
      />

      <!-- ── Redline zone fill arc ── -->
      <path
          v-if="redlineArcPath"
          :d="redlineArcPath"
          fill="none"
          :stroke="`url(#arc-gradient-red-${uid})`"
          :stroke-width="TRACK_WIDTH"
          stroke-linecap="round"
          :filter="`url(#redline-glow-${uid})`"
          class="gauge-arc-redline"
      />

      <!-- ── Tick marks + labels ── -->
      <g class="gauge-ticks">
        <template v-for="tick in ticks" :key="tick.label">
          <!-- Major tick line -->
          <line
              :x1="tick.outerX"
              :y1="tick.outerY"
              :x2="tick.innerX"
              :y2="tick.innerY"
              :stroke="tick.isRedline ? '#ef4444' : '#94a3b8'"
              :stroke-width="tick.isRedline ? 2 : 1.5"
              stroke-linecap="round"
          />
          <!-- Tick label -->
          <text
              :x="tick.labelX"
              :y="tick.labelY"
              text-anchor="middle"
              dominant-baseline="central"
              :fill="tick.isRedline ? '#ef4444' : '#94a3b8'"
              :font-size="LABEL_FONT_SIZE"
              font-family="'DIN Alternate', 'Barlow', 'Rajdhani', monospace"
              font-weight="600"
              class="gauge-tick-label"
          >{{ tick.label }}</text>
        </template>
      </g>

      <!-- ── Minor tick marks ── -->
      <g class="gauge-minor-ticks">
        <template v-for="tick in minorTicks" :key="`minor-${tick.angle}`">
          <line
              :x1="tick.outerX"
              :y1="tick.outerY"
              :x2="tick.innerX"
              :y2="tick.innerY"
              stroke="#ededed"
              stroke-width="1"
              stroke-linecap="round"
          />
        </template>
      </g>

      <!-- ── Unit label ── -->
      <text
          :x="CX"
          :y="CY + R * 0.48"
          text-anchor="middle"
          dominant-baseline="central"
          fill="#475569"
          :font-size="LABEL_FONT_SIZE * 0.85"
          font-family="'DIN Alternate', 'Barlow', 'Rajdhani', monospace"
          font-weight="500"
          letter-spacing="2"
          class="gauge-unit"
      >×1000 RPM</text>

      <!-- ── Digital value display ── -->
      <text
          :x="CX"
          :y="CY + R * 0.68"
          text-anchor="middle"
          dominant-baseline="central"
          :fill="isInRedline ? '#ef4444' : '#e2e8f0'"
          :font-size="LABEL_FONT_SIZE * 1.35"
          font-family="'DIN Alternate', 'Barlow', 'Rajdhani', 'Courier New', monospace"
          font-weight="700"
          class="gauge-digital-value"
      >{{ formattedRpm }}</text>

      <!-- ── Needle ── -->
      <g
          :style="`transform: rotate(${needleAngleDeg - 90}deg); transform-origin: ${CX}px ${CY}px; transition: transform 50ms cubic-bezier(0.25, 0.1, 0.25, 1);`"
          :filter="`url(#needle-shadow-${uid})`"
          class="gauge-needle-group"
      >
        <!-- Needle body -->
        <polygon
            :points="needlePoints"
            :fill="needleColor"
            class="gauge-needle"
        />
        <!-- Needle base accent (small triangle at bottom) -->
        <polygon
            :points="needleBasePoints"
            fill="#334155"
            class="gauge-needle-base"
        />
      </g>

      <!-- ── Center hub ── -->
      <circle
          :cx="CX"
          :cy="CY"
          :r="HUB_RADIUS"
          :fill="`url(#hub-gradient-${uid})`"
          stroke="#475569"
          stroke-width="1.5"
          class="gauge-hub"
      />
      <circle
          :cx="CX"
          :cy="CY"
          :r="HUB_RADIUS * 0.35"
          fill="#0f172a"
          class="gauge-hub-dot"
      />
    </svg>
  </div>
</template>


<style scoped>
.rpm-gauge-wrapper {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  border-radius: 50%;
  background: radial-gradient(circle at 40% 35%, #1e293b, #0f172a);
  box-shadow:
      0 8px 32px rgba(0, 0, 0, 0.6),
      inset 0 1px 0 rgba(255, 255, 255, 0.05),
      inset 0 -1px 0 rgba(0, 0, 0, 0.4);
  padding: 4px;
  position: relative;
}

.rpm-gauge--bordered {
  border: 2px solid #334155;
  box-shadow:
      0 8px 32px rgba(0, 0, 0, 0.6),
      0 0 0 1px rgba(255, 255, 255, 0.04),
      inset 0 1px 0 rgba(255, 255, 255, 0.05),
      inset 0 -1px 0 rgba(0, 0, 0, 0.4);
}

.rpm-gauge-svg {
  display: block;
  overflow: visible;
}

/* Smooth needle animation via CSS transition on the SVG transform attribute */
/* Note: We use CSS transitions (not rAF) because:
   - The needle position is a pure function of a reactive prop (value)
   - Vue reactivity handles re-renders; we only need to animate between states
   - CSS transitions are GPU-accelerated and composited off the main thread
   - rAF would require managing animation state manually and add complexity
   - 50ms is fast enough to feel responsive without jitter */
.gauge-needle-group {
  will-change: transform;
}

.gauge-digital-value {
  font-variant-numeric: tabular-nums;
  transition: fill 200ms ease;
}

.gauge-tick-label {
  user-select: none;
}

.gauge-face {
  /* inset is not valid in drop-shadow(); depth is conveyed by the radial gradient */
}
</style>