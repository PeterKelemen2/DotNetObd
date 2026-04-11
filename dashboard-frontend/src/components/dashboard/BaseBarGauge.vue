<script setup>
import { ref, computed } from 'vue'
import defaultOverlayImage from '../../assets/Ford_Focus_Mk_I_wordmark.svg'
import { formatByHint } from '@/utils/formatByHint'

// ─── Dynamic layout — all positions derived from props.width / props.height ──
// The SVG viewBox is set to props.width × props.height so the coordinate system
// always matches the rendered size 1:1 with no distortion.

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
  /** Redline side: 'high' (>= threshold) or 'low' (<= threshold). */
  redlineDirection: { type: String, default: 'high' },
  /** Rendered width in CSS pixels */
  width:            { type: Number, default: 400 },
  /** Rendered height in CSS pixels */
  height:           { type: Number, default: 64 },
  /** Text shown below the bar (e.g. "×1000 RPM", "km/h", "°C") */
  unit:             { type: String, default: '' },
  /** Accessible label prefix used in aria-label */
  label:            { type: String, default: 'Gauge' },
  /** Step between major ticks in domain units */
  tickStep:         { type: Number, default: 1 },
  /**
   * Number of subdivisions between each major tick.
   * Visible minor ticks = minorTickCount - 1  (e.g. 5 → 4 minor ticks).
   */
  minorTickCount:   { type: Number, default: 5 },
  /**
   * Values to highlight with a custom color.
   * Each entry is either a plain number (uses needleColor) or { value, color? }.
   */
  highlightTicks:   { type: Array, default: () => [] },
  /** Show / hide the major and minor tick lines */
  showTicks:        { type: Boolean, default: true },
  /** Show / hide the tick labels above the bar */
  showLabels:       { type: Boolean, default: true },
  /** Show / hide the digital value readout inside the bar */
  showValue:        { type: Boolean, default: true },
  /**
   * Path/URL of the image to overlay on the bar face.
   * Defaults to the SVG asset in the assets folder.
   */
  overlayImage:     { type: String, default: defaultOverlayImage },
  /**
   * Display value (value / multiplier) at which the overlay image starts to appear.
   * If null the overlay is hidden entirely.
   */
  overlayFadeStart: { type: Number, default: null },
  /**
   * Display value (value / multiplier) at which the overlay image is fully visible.
   * If null the overlay is hidden entirely.
   */
  overlayFadeEnd:   { type: Number, default: null },
})

// ─── Unique instance ID ───────────────────────────────────────────────────────

const uid = ref(Math.random().toString(36).slice(2, 8))

// ─── Proportional layout (adaptive — only reserves space for visible elements) ─

const PAD_X    = computed(() => Math.round(props.width  * 0.05))   // ~5 % of width
const BAR_X    = computed(() => PAD_X.value)
const BAR_W    = computed(() => props.width - 2 * PAD_X.value)

const BAR_H    = computed(() => Math.round(props.height * 0.3125))
const BAR_R    = computed(() => Math.max(3, Math.round(props.height * 0.078)))

const TICK_H    = computed(() => Math.round(props.height * 0.125))
const MTICK_H   = computed(() => Math.round(props.height * 0.078))

const FS_LABEL  = computed(() => Math.max(7,  Math.round(props.height * 0.14)))
const FS_VALUE  = computed(() => Math.max(9,  Math.round(props.height * 0.1875)))

// Vertical space reserved ABOVE the bar — shrinks when ticks/labels are hidden
const topAreaH = computed(() => {
  if (!props.showTicks) return 0
  const tickGap = Math.round(props.height * 0.0625)
  if (props.showLabels) {
    return Math.round(FS_LABEL.value * 1.5) + TICK_H.value + tickGap
  }
  return TICK_H.value + tickGap
})

// Vertical space reserved BELOW the bar — shrinks when unit is absent
const bottomAreaH = computed(() =>
  props.unit ? Math.round(FS_LABEL.value * 1.8) : 0
)

// BAR_Y: place bar after top-area, then split any leftover space evenly
const BAR_Y = computed(() => {
  const usedH = topAreaH.value + BAR_H.value + bottomAreaH.value
  const spare = Math.max(0, props.height - usedH)
  return topAreaH.value + Math.round(spare / 2)
})

// Tick positions — anchored relative to BAR_Y
const TICK_BOT  = computed(() => BAR_Y.value - Math.round(props.height * 0.0625))
const TICK_TOP  = computed(() => TICK_BOT.value - TICK_H.value)
const MTICK_TOP = computed(() => TICK_BOT.value - MTICK_H.value)

// Label text sits above the tick lines
const LABEL_Y   = computed(() => TICK_TOP.value - Math.round(FS_LABEL.value * 0.7))

// Unit text sits below the bar
const UNIT_Y    = computed(() => BAR_Y.value + BAR_H.value + Math.round(FS_LABEL.value * 0.9))

// Gradient extents in user-space coordinates
const GRAD_X1   = computed(() => BAR_X.value)
const GRAD_X2   = computed(() => BAR_X.value + BAR_W.value)

// ─── Value mapping ────────────────────────────────────────────────────────────

function valueToX(val) {
  const clamped    = Math.min(Math.max(val, props.min), props.max)
  const normalized = (clamped - props.min) / (props.max - props.min)
  return BAR_X.value + normalized * BAR_W.value
}

const displayValue = computed(() => props.value / props.multiplier)
const formattedValue = computed(() =>
  formatByHint(props.value, props.formatHint, { includePercentSymbol: false }))

function isValueInRedline(value) {
  return props.redlineDirection === 'low'
    ? value <= props.redlineThreshold
    : value >= props.redlineThreshold
}

const isInRedline = computed(() => isValueInRedline(displayValue.value))
const currentX = computed(() => valueToX(displayValue.value))
const redlineX = computed(() => valueToX(props.redlineThreshold))

// ─── Bar fill geometry ────────────────────────────────────────────────────────

/** Normal-coloured fill section of the active bar. */
const normalFillW = computed(() => {
  if (props.redlineDirection === 'low') {
    // Low-side warning: when in redline, the filled section is fully red.
    return isInRedline.value ? 0 : Math.max(0, currentX.value - BAR_X.value)
  }

  // High-side warning (default): normal until threshold, then red overlay.
  const endX = Math.min(currentX.value, redlineX.value)
  return Math.max(0, endX - BAR_X.value)
})

/** Redline-coloured fill section of the active bar. */
const redlineFillX = computed(() =>
  props.redlineDirection === 'low' ? BAR_X.value : redlineX.value)

const redlineFillW = computed(() => {
  if (!isInRedline.value) return 0

  if (props.redlineDirection === 'low')
    return Math.max(0, currentX.value - BAR_X.value)

  return Math.max(0, currentX.value - redlineX.value)
})

// ─── Tick geometry ────────────────────────────────────────────────────────────

function buildHighlightMap(items, defaultColor) {
  const map = new Map()
  for (const item of (items ?? [])) {
    if (typeof item === 'number') {
      map.set(Math.round(item * 1e8) / 1e8, defaultColor)
    } else {
      map.set(Math.round(item.value * 1e8) / 1e8, item.color ?? defaultColor)
    }
  }
  return map
}

const snap = v => Math.round(v * 1e8) / 1e8

const ticks = computed(() => {
  const result = []
  const step   = props.tickStep ?? 1
  const hMap   = buildHighlightMap(props.highlightTicks, props.needleColor)
  for (let v = props.min; v <= props.max; v += step) {
    const x  = valueToX(v)
    const hc = hMap.get(snap(v)) ?? null
    result.push({
      x,
      label:          String(v),
      isRedline:      isValueInRedline(v),
      isHighlighted:  hc !== null,
      highlightColor: hc,
    })
  }
  return result
})

const minorTicks = computed(() => {
  const result = []
  const step   = props.tickStep ?? 1
  const count  = props.minorTickCount ?? 5
  const hMap   = buildHighlightMap(props.highlightTicks, props.needleColor)
  for (let mv = props.min; mv < props.max; mv += step) {
    for (let j = 1; j < count; j++) {
      const v = mv + j * (step / count)
      if (v >= props.max) break
      const x  = valueToX(v)
      const hc = hMap.get(snap(v)) ?? null
      result.push({ x, isHighlighted: hc !== null, highlightColor: hc })
    }
  }
  return result
})

// ─── Overlay opacity ──────────────────────────────────────────────────────────

const overlayOpacity = computed(() => {
  if (props.overlayFadeStart === null || props.overlayFadeEnd === null) return 0
  if (props.overlayFadeEnd <= props.overlayFadeStart) return 0
  const dv = displayValue.value
  if (dv <= props.overlayFadeStart) return 0
  if (dv >= props.overlayFadeEnd) return 1
  return (dv - props.overlayFadeStart) / (props.overlayFadeEnd - props.overlayFadeStart)
})
</script>

<template>
  <div
      class="bar-gauge-wrapper"
      :class="{ 'bar-gauge--bordered': showBorder }"
      :style="{ width: width + 'px', height: height + 'px' }"
  >
    <svg
        :viewBox="`0 0 ${width} ${height}`"
        width="100%"
        height="100%"
        class="bar-gauge-svg"
        :aria-label="`${label}: ${formattedValue}`"
        role="img"
    >
      <defs>
        <!-- Clip the fill rects to the rounded bar shape -->
        <clipPath :id="`bar-clip-${uid}`">
          <rect :x="BAR_X" :y="BAR_Y" :width="BAR_W" :height="BAR_H" :rx="BAR_R" />
        </clipPath>

        <!-- Normal fill gradient — user space so colour spread is always full-width -->
        <linearGradient
            :id="`bar-normal-${uid}`"
            gradientUnits="userSpaceOnUse"
            :x1="GRAD_X1" y1="0" :x2="GRAD_X2" y2="0"
        >
          <stop offset="0%"   stop-color="#334155" />
          <stop offset="100%" stop-color="#64748b" />
        </linearGradient>

        <!-- Redline fill gradient — direction follows redline side -->
        <linearGradient
            :id="`bar-red-${uid}`"
            gradientUnits="userSpaceOnUse"
            :x1="redlineDirection === 'low' ? BAR_X : redlineX"
            y1="0"
            :x2="redlineDirection === 'low' ? redlineX : GRAD_X2"
            y2="0"
        >
          <stop offset="0%"   stop-color="#ef4444" />
          <stop offset="100%" stop-color="#ff2020" />
        </linearGradient>

        <!-- Vertical depth shine over the top half of the bar -->
        <linearGradient :id="`bar-shine-${uid}`" x1="0%" y1="0%" x2="0%" y2="100%">
          <stop offset="0%"   stop-color="rgba(255,255,255,0.10)" />
          <stop offset="50%"  stop-color="rgba(255,255,255,0.03)" />
          <stop offset="100%" stop-color="rgba(0,0,0,0.15)" />
        </linearGradient>

        <!-- Face background gradient (top → bottom) -->
        <linearGradient :id="`bar-face-${uid}`" x1="0%" y1="0%" x2="0%" y2="100%">
          <stop offset="0%"   stop-color="#1e293b" />
          <stop offset="100%" stop-color="#0f172a" />
        </linearGradient>

        <!-- Redline glow filter -->
        <filter :id="`bar-red-glow-${uid}`" x="-10%" y="-80%" width="120%" height="260%">
          <feDropShadow dx="0" dy="0" stdDeviation="4"
                        flood-color="#ef4444" flood-opacity="0.65" />
        </filter>
      </defs>

      <!-- ── Face background ── -->
      <rect x="0" y="0" :width="width" :height="height" rx="5"
            :fill="`url(#bar-face-${uid})`" class="bar-gauge-face" />

      <!-- ── Tick marks ── -->
      <g v-if="showTicks" class="bar-gauge-ticks">
        <template v-for="tick in ticks" :key="tick.label">
          <line
              :x1="tick.x" :y1="TICK_TOP" :x2="tick.x" :y2="TICK_BOT"
              :stroke="tick.isHighlighted ? tick.highlightColor
                      : tick.isRedline    ? '#ef4444'
                      :                    '#94a3b8'"
              :stroke-width="tick.isHighlighted ? 2.5 : tick.isRedline ? 2 : 1.5"
              stroke-linecap="round"
          />
          <text
              v-if="showLabels"
              :x="tick.x" :y="LABEL_Y"
              text-anchor="middle" dominant-baseline="central"
              :fill="tick.isHighlighted ? tick.highlightColor
                    : tick.isRedline    ? '#ef4444'
                    :                    '#94a3b8'"
              :font-size="FS_LABEL"
              font-family="'DIN Alternate', 'Barlow', 'Rajdhani', monospace"
              font-weight="600"
              class="bar-gauge-tick-label"
          >{{ tick.label }}</text>
        </template>
      </g>

      <!-- ── Minor tick marks ── -->
      <g v-if="showTicks" class="bar-gauge-minor-ticks">
        <template v-for="tick in minorTicks" :key="`m-${tick.x}`">
          <line
              :x1="tick.x" :y1="MTICK_TOP" :x2="tick.x" :y2="TICK_BOT"
              :stroke="tick.isHighlighted ? tick.highlightColor : '#475569'"
              :stroke-width="tick.isHighlighted ? 2 : 1"
              stroke-linecap="round"
          />
        </template>
      </g>

      <!-- ── Track (full-width background bar) ── -->
      <rect
          :x="BAR_X" :y="BAR_Y" :width="BAR_W" :height="BAR_H" :rx="BAR_R"
          fill="#1e3a5f" class="bar-gauge-track"
      />

      <!-- ── Fill layers — all clipped to the rounded bar shape ── -->
      <g :clip-path="`url(#bar-clip-${uid})`">
        <rect
            v-if="normalFillW > 0"
            :x="BAR_X" :y="BAR_Y" :width="normalFillW" :height="BAR_H"
            :fill="`url(#bar-normal-${uid})`"
            class="bar-gauge-fill-normal"
        />

        <rect
            v-if="redlineFillW > 0"
            :x="redlineFillX" :y="BAR_Y" :width="redlineFillW" :height="BAR_H"
            :fill="`url(#bar-red-${uid})`"
            :filter="`url(#bar-red-glow-${uid})`"
            class="bar-gauge-fill-redline"
        />

        <!-- Leading-edge highlight — thin bright line at the current value -->
        <rect
            v-if="normalFillW > 0 || redlineFillW > 0"
            :x="currentX - 1" :y="BAR_Y" width="2" :height="BAR_H"
            fill="rgba(255,255,255,0.30)"
            class="bar-gauge-leading-edge"
        />

        <!-- Depth shine overlay -->
        <rect
            :x="BAR_X" :y="BAR_Y" :width="BAR_W" :height="BAR_H"
            :fill="`url(#bar-shine-${uid})`"
            class="bar-gauge-shine"
        />
      </g>

      <!-- ── Overlay image (fades in as value approaches overlayFadeEnd) ── -->
      <image
          v-if="overlayImage && overlayFadeStart !== null && overlayFadeEnd !== null"
          :href="overlayImage"
          :x="BAR_X + BAR_W / 2 - BAR_H * 0.5"
          :y="BAR_Y"
          :width="BAR_H"
          :height="BAR_H"
          :opacity="overlayOpacity"
          preserveAspectRatio="xMidYMid meet"
          class="bar-gauge-overlay"
      />

      <!-- ── Digital value (centred inside the bar) ── -->
      <text
          v-if="showValue"
          :x="BAR_X + BAR_W / 2" :y="BAR_Y + BAR_H / 2"
          text-anchor="middle" dominant-baseline="central"
          :fill="isInRedline ? '#ef4444' : '#e2e8f0'"
          :font-size="FS_VALUE"
          font-family="'DIN Alternate', 'Barlow', 'Rajdhani', 'Courier New', monospace"
          font-weight="700"
          class="bar-gauge-digital-value"
      >{{ formattedValue }}</text>

      <!-- ── Unit label (below the bar, right-aligned) ── -->
      <text
          v-if="unit"
          :x="BAR_X + BAR_W" :y="UNIT_Y"
          text-anchor="end" dominant-baseline="central"
          fill="#475569" :font-size="FS_LABEL"
          font-family="'DIN Alternate', 'Barlow', 'Rajdhani', monospace"
          font-weight="500" letter-spacing="1"
          class="bar-gauge-unit"
      >{{ unit }}</text>
    </svg>
  </div>
</template>

<style scoped>
.bar-gauge-wrapper {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  border-radius: 8px;
  background: linear-gradient(180deg, #1e293b, #0f172a);
  box-shadow:
      0 6px 24px rgba(0, 0, 0, 0.55),
      inset 0 1px 0 rgba(255, 255, 255, 0.05),
      inset 0 -1px 0 rgba(0, 0, 0, 0.4);
  padding: 0;
  position: relative;
  overflow: hidden;
}

.bar-gauge--bordered {
  border: 2px solid #334155;
  box-shadow:
      0 6px 24px rgba(0, 0, 0, 0.55),
      0 0 0 1px rgba(255, 255, 255, 0.04),
      inset 0 1px 0 rgba(255, 255, 255, 0.05),
      inset 0 -1px 0 rgba(0, 0, 0, 0.4);
}

.bar-gauge-svg {
  display: block;
}

/* Animate fill width changes */
.bar-gauge-fill-normal,
.bar-gauge-fill-redline,
.bar-gauge-leading-edge {
  transition: width 50ms cubic-bezier(0.25, 0.1, 0.25, 1),
              x     50ms cubic-bezier(0.25, 0.1, 0.25, 1);
}

.bar-gauge-digital-value {
  font-variant-numeric: tabular-nums;
  transition: fill 200ms ease;
}

.bar-gauge-tick-label {
  user-select: none;
}

.bar-gauge-overlay {
  transition: opacity 150ms ease;
  pointer-events: none;
}
</style>

