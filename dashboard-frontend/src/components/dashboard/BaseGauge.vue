<script setup>
import { ref, computed } from 'vue'
import {
  SVG_SIZE, CX, CY, R, TRACK_WIDTH, LABEL_FONT_SIZE, HUB_RADIUS, faceRadius,
} from './composables/gaugeConstants.js'
import { useGaugeMath }   from './composables/useGaugeMath.js'
import { useGaugeTicks }  from './composables/useGaugeTicks.js'
import { useGaugeNeedle } from './composables/useGaugeNeedle.js'
import defaultOverlayImage from '../../assets/Ford_Focus_Mk_I_wordmark.svg'

// ─── Props ────────────────────────────────────────────────────────────────────

const props = defineProps({
  value:            { type: Number, required: true },
  min:              { type: Number, default: 0 },
  max:              { type: Number, default: 10 },
  multiplier:       { type: Number, default: 1 },
  formatHint:       { type: String, default: 'Default' },
  needleColor:      { type: String,  default: '#ff3b3b' },
  showBorder:       { type: Boolean, default: false },
  redlineThreshold: { type: Number, default: 8 },
  size:             { type: Number, default: 320 },
  /** Text shown beneath the arc (e.g. "×1000 RPM", "km/h", "°C") */
  unit:             { type: String, default: '' },
  /** Accessible label prefix used in aria-label (e.g. "RPM Gauge") */
  label:            { type: String, default: 'Gauge' },
  /** Step between major ticks in domain units (e.g. 1 for RPM, 20 for speed) */
  tickStep:         { type: Number, default: 1 },
  /**
   * Number of subdivisions between each major tick.
   * Visible minor ticks = minorTickCount - 1  (e.g. 5 → 4 minor ticks).
   */
  minorTickCount:   { type: Number, default: 5 },
  /**
   * Values to highlight with a custom color.
   * Each entry is either a plain number (uses needleColor) or { value, color? }.
   * Works on both major and minor ticks.
   * Example: [50]  or  [{ value: 50, color: '#facc15' }]
   */
  highlightTicks:   { type: Array, default: () => [] },
  /**
   * Path/URL of the image to overlay on the gauge face.
   * Defaults to the SVG asset in the assets folder.
   */
  overlayImage:     { type: String, default: defaultOverlayImage },
  /**
   * Display value (value / multiplier) at which the overlay image begins to appear (opacity 0 → 1).
   * If null the overlay is hidden entirely.
   */
  overlayFadeStart: { type: Number, default: null },
  /**
   * Display value (value / multiplier) at which the overlay image is fully visible (opacity 1).
   * If null the overlay is hidden entirely.
   */
  overlayFadeEnd:   { type: Number, default: null },
})

// ─── Unique instance ID ───────────────────────────────────────────────────────
// Prevents SVG filter/gradient ID collisions when multiple gauges are on the page.

const uid = ref(Math.random().toString(36).slice(2, 8))

// ─── Composables ─────────────────────────────────────────────────────────────

const {
  valueToAngle,
  formattedValue,
  isInRedline,
  needleAngleDeg,
  fullArcPath,
  normalArcPath,
  redlineArcPath,
} = useGaugeMath(props)

const { ticks, minorTicks } = useGaugeTicks(props, valueToAngle)
const { needlePath, needleShadowColor } = useGaugeNeedle(props)

// ─── Overlay image opacity ────────────────────────────────────────────────────

/**
 * Linearly interpolates opacity from 0 → 1 as displayValue moves from
 * overlayFadeStart → overlayFadeEnd.  Returns 0 when either threshold is null.
 */
const overlayOpacity = computed(() => {
  if (props.overlayFadeStart === null || props.overlayFadeEnd === null) return 0
  if (props.overlayFadeEnd <= props.overlayFadeStart) return 0
  const dv = props.value / props.multiplier
  if (dv <= props.overlayFadeStart) return 0
  if (dv >= props.overlayFadeEnd) return 1
  return (dv - props.overlayFadeStart) / (props.overlayFadeEnd - props.overlayFadeStart)
})
</script>

<template>
  <div
      class="gauge-wrapper"
      :class="{ 'gauge--bordered': showBorder }"
      :style="{ width: size + 'px', height: size + 'px' }"
  >
    <svg
        :viewBox="`0 0 ${SVG_SIZE} ${SVG_SIZE}`"
        :width="size"
        :height="size"
        class="gauge-svg"
        :aria-label="`${label}: ${formattedValue}`"
        role="img"
    >
      <defs>
        <!-- Needle drop shadow filter -->
        <filter :id="`needle-shadow-${uid}`" x="-50%" y="-50%" width="200%" height="200%">
          <feDropShadow dx="0" dy="0" stdDeviation="3"
                        :flood-color="needleShadowColor" flood-opacity="0.7" />
        </filter>

        <!-- Normal arc gradient -->
        <linearGradient :id="`arc-gradient-normal-${uid}`" x1="0%" y1="0%" x2="100%" y2="0%">
          <stop offset="0%"   stop-color="#334155" />
          <stop offset="100%" stop-color="#64748b" />
        </linearGradient>

        <!-- Redline arc gradient -->
        <linearGradient :id="`arc-gradient-red-${uid}`" x1="0%" y1="0%" x2="100%" y2="0%">
          <stop offset="0%"   stop-color="#ef4444" />
          <stop offset="100%" stop-color="#ff2020" />
        </linearGradient>

        <!-- Face radial gradient for depth -->
        <radialGradient :id="`face-gradient-${uid}`" cx="50%" cy="50%" r="50%">
          <stop offset="0%"   stop-color="#1e293b" />
          <stop offset="100%" stop-color="#0f172a" />
        </radialGradient>

        <!-- Hub gradient -->
        <radialGradient :id="`hub-gradient-${uid}`" cx="40%" cy="35%" r="60%">
          <stop offset="0%"   stop-color="#475569" />
          <stop offset="100%" stop-color="#1e293b" />
        </radialGradient>
      </defs>

      <!-- Gauge face background -->
      <circle :cx="CX" :cy="CY" :r="faceRadius"
              :fill="`url(#face-gradient-${uid})`" class="gauge-face" />

      <!-- ── Track: full background arc ── -->
      <path :d="fullArcPath" fill="none" stroke="#1e3a5f"
            :stroke-width="TRACK_WIDTH" stroke-linecap="round" class="gauge-track" />

      <!-- ── Active fill arc (tracks the needle) ── -->
      <path v-if="normalArcPath" :d="normalArcPath" fill="none"
            :stroke="`url(#arc-gradient-normal-${uid})`"
            :stroke-width="TRACK_WIDTH" stroke-linecap="butt" class="gauge-arc-normal" />

      <!-- ── Redline overlay arc (drawn on top, recolors the redline zone) ── -->
      <path v-if="redlineArcPath" :d="redlineArcPath" fill="none"
            :stroke="`url(#arc-gradient-red-${uid})`"
            :stroke-width="TRACK_WIDTH" stroke-linecap="butt"
            class="gauge-arc-redline"
            />
            
      

      <!-- ── Tick marks + labels ── -->
      <g class="gauge-ticks">
        <template v-for="tick in ticks" :key="tick.label">
          <line :x1="tick.outerX" :y1="tick.outerY" :x2="tick.innerX" :y2="tick.innerY"
                :stroke="tick.isHighlighted ? tick.highlightColor : tick.isRedline ? '#ef4444' : '#94a3b8'"
                :stroke-width="tick.isHighlighted ? 2.5 : tick.isRedline ? 2 : 1.5"
                stroke-linecap="round" />
          <text :x="tick.labelX" :y="tick.labelY"
                text-anchor="middle" dominant-baseline="central"
                :fill="tick.isHighlighted ? tick.highlightColor : tick.isRedline ? '#ef4444' : '#94a3b8'"
                :font-size="LABEL_FONT_SIZE"
                font-family="'DIN Alternate', 'Barlow', 'Rajdhani', monospace"
                font-weight="600" class="gauge-tick-label">{{ tick.label }}</text>
        </template>
      </g>

      <!-- ── Minor tick marks ── -->
      <g class="gauge-minor-ticks">
        <template v-for="tick in minorTicks" :key="`minor-${tick.angle}`">
          <line :x1="tick.outerX" :y1="tick.outerY" :x2="tick.innerX" :y2="tick.innerY"
                :stroke="tick.isHighlighted ? tick.highlightColor : '#ededed'"
                :stroke-width="tick.isHighlighted ? 3 : 1"
                stroke-linecap="round" />
        </template>
      </g>

      <!-- ── Unit label ── -->
      <text v-if="unit"
            :x="CX" :y="CY + R * 0.48"
            text-anchor="middle" dominant-baseline="central"
            fill="#475569" :font-size="LABEL_FONT_SIZE * 0.85"
            font-family="'DIN Alternate', 'Barlow', 'Rajdhani', monospace"
            font-weight="500" letter-spacing="2" class="gauge-unit">{{ unit }}</text>

      <!-- ── Digital value display ── -->
      <text :x="CX" :y="CY + R * 0.68"
            text-anchor="middle" dominant-baseline="central"
            :fill="isInRedline ? '#ef4444' : '#e2e8f0'"
            :font-size="LABEL_FONT_SIZE * 1.35"
            font-family="'DIN Alternate', 'Barlow', 'Rajdhani', 'Courier New', monospace"
            font-weight="700" class="gauge-digital-value">{{ formattedValue }}</text>

      <!-- ── Overlay image (fades in as value approaches overlayFadeEnd) ── -->
      <image
          v-if="overlayImage && (overlayFadeStart !== null) && (overlayFadeEnd !== null)"
          :href="overlayImage"
          :x="CX - faceRadius * 0.45"
          :y="CY - faceRadius * 0.55"
          :width="faceRadius * 0.9"
          :height="faceRadius * 0.9"
          :opacity="overlayOpacity"
          preserveAspectRatio="xMidYMid meet"
          class="gauge-overlay-image"
      />

      <!-- ── Needle ── -->
      <g :style="`transform: rotate(${needleAngleDeg - 90}deg); transform-origin: ${CX}px ${CY}px; transition: transform 50ms cubic-bezier(0.25, 0.1, 0.25, 1);`"
         :filter="`url(#needle-shadow-${uid})`" class="gauge-needle-group">
        <path :d="needlePath" :fill="needleColor" class="gauge-needle" />
      </g>

      <!-- ── Center hub ── -->
      <circle :cx="CX" :cy="CY" :r="HUB_RADIUS"
              :fill="`url(#hub-gradient-${uid})`" stroke="#475569" stroke-width="1.5"
              class="gauge-hub" />
      <circle :cx="CX" :cy="CY" :r="HUB_RADIUS * 0.0"
              fill="#0f172a" class="gauge-hub-dot" />
    </svg>
  </div>
</template>

<style scoped>
.gauge-wrapper {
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

.gauge--bordered {
  border: 2px solid #334155;
  box-shadow:
      0 8px 32px rgba(0, 0, 0, 0.6),
      0 0 0 1px rgba(255, 255, 255, 0.04),
      inset 0 1px 0 rgba(255, 255, 255, 0.05),
      inset 0 -1px 0 rgba(0, 0, 0, 0.4);
}

.gauge-svg {
  display: block;
  overflow: visible;
}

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

.gauge-arc-redline {
  filter: drop-shadow(0 0 6px rgba(239, 68, 68, 0.7));
}

.gauge-overlay-image {
  transition: opacity 150ms ease;
  pointer-events: none;
}
</style>

