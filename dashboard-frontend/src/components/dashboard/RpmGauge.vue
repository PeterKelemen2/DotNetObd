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
              dy="2"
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
              stroke="#334155"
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

<script setup>
import { computed, ref, onMounted } from 'vue'

// ─── Props ────────────────────────────────────────────────────────────────────

const props = defineProps({
  value: {
    type: Number,
    required: true,
  },
  min: {
    type: Number,
    default: 0,
  },
  max: {
    type: Number,
    default: 7,
  },
  multiplier: {
    type: Number,
    default: 1000,
  },
  needleColor: {
    type: String,
    default: '#ff3b3b',
  },
  showBorder: {
    type: Boolean,
    default: false,
  },
  redlineThreshold: {
    type: Number,
    default: 6,
  },
  size: {
    type: Number,
    default: 320,
  },
})

// ─── Constants ────────────────────────────────────────────────────────────────

// SVG coordinate space — all geometry is computed in this space
const SVG_SIZE = 300
const CX = SVG_SIZE / 2        // 150
const CY = SVG_SIZE / 2        // 150

// Arc geometry
// Start: 225° (7–8 o'clock), End: 315° total sweep = 270°
// In SVG, 0° is at 3 o'clock, angles increase clockwise.
const ARC_START_DEG = 135      // 7–8 o'clock position
const ARC_END_DEG   = 405     // = 225 + 270 → equivalent to 135° (4–5 o'clock)
const ARC_SWEEP_DEG = ARC_END_DEG - ARC_START_DEG  // 270°

const R           = 108        // arc radius
const TRACK_WIDTH = 10         // stroke width of arc track
const LABEL_FONT_SIZE = 11
const HUB_RADIUS  = 10
const TICK_OUTER  = R + 6      // tick starts just outside arc
const TICK_INNER  = R - 4      // tick ends just inside arc
const MINOR_TICK_OUTER = R + 3
const MINOR_TICK_INNER = R - 2
const LABEL_DIST  = R + 22     // label distance from center

const faceRadius = R + TRACK_WIDTH / 2 + 30

// Unique ID for SVG filter/gradient IDs (avoids collisions when multiple gauges are mounted)
const uid = ref(Math.random().toString(36).slice(2, 8))

// ─── Angle Mapping ────────────────────────────────────────────────────────────
//
// Strategy:
//   1. Clamp value between min and max
//   2. Normalize: t = (value - min) / (max - min)  →  [0, 1]
//   3. Map to arc: angleDeg = ARC_START_DEG + t * ARC_SWEEP_DEG
//
// The same function is used for the needle, normal arc endpoint, and
// redline arc start/end — guaranteeing visual consistency with no hardcoding.

/**
 * Map a domain value to a SVG rotation angle (degrees).
 * @param {number} val - The domain value (e.g. RPM unit like 3.5)
 * @returns {number} angle in degrees (SVG convention: 0° = 3 o'clock, clockwise)
 */
function valueToAngle(val) {
  const clamped   = Math.min(Math.max(val, props.min), props.max)
  const normalized = (clamped - props.min) / (props.max - props.min)
  return ARC_START_DEG + normalized * ARC_SWEEP_DEG
}

// ─── SVG Arc Path Helper ──────────────────────────────────────────────────────
//
// SVG arcs use: A rx ry x-rotation large-arc-flag sweep-flag x y
// sweep-flag=1 → clockwise (matches our angle convention)
// large-arc-flag → 1 if arc > 180°, else 0

/**
 * Convert polar (angle in degrees) to Cartesian coordinates.
 */
function polarToCartesian(cx, cy, r, angleDeg) {
  const rad = (angleDeg * Math.PI) / 180
  return {
    x: cx + r * Math.cos(rad),
    y: cy + r * Math.sin(rad),
  }
}

/**
 * Build an SVG arc path string between two angles.
 * @param {number} startDeg - Start angle in degrees
 * @param {number} endDeg   - End angle in degrees
 * @param {number} r        - Radius
 * @returns {string} SVG path `d` attribute
 */
function arcPath(startDeg, endDeg, r = R) {
  const start = polarToCartesian(CX, CY, r, startDeg)
  const end   = polarToCartesian(CX, CY, r, endDeg)
  const sweep = endDeg - startDeg
  const largeArc = Math.abs(sweep) > 180 ? 1 : 0
  const sweepFlag = sweep >= 0 ? 1 : 0
  return `M ${start.x} ${start.y} A ${r} ${r} 0 ${largeArc} ${sweepFlag} ${end.x} ${end.y}`
}

// ─── Computed Values ──────────────────────────────────────────────────────────

/** Display value: raw RPM divided by multiplier */
const displayValue = computed(() => props.value / props.multiplier)

/** Formatted for digital display */
const formattedRpm = computed(() => props.value.toLocaleString())

/** Is current value in the redline zone? */
const isInRedline = computed(() => displayValue.value >= props.redlineThreshold)

/** Needle angle in degrees */
const needleAngleDeg = computed(() => valueToAngle(displayValue.value))

/** Full background arc (entire sweep) */
const fullArcPath = computed(() => arcPath(ARC_START_DEG, ARC_END_DEG))

/**
 * Normal zone arc: from ARC_START (min) → angle at redlineThreshold
 * Only rendered if current value is non-zero.
 */
const normalArcPath = computed(() => {
  const redlineAngle = valueToAngle(props.redlineThreshold)
  const normalEnd    = Math.min(needleAngleDeg.value, redlineAngle)
  if (normalEnd <= ARC_START_DEG) return null
  return arcPath(ARC_START_DEG, normalEnd)
})

/**
 * Redline zone arc: from redlineThreshold → needle position (capped at max)
 * Only rendered when value exceeds redlineThreshold.
 * Starts 0.3° before the threshold so the round cap of the normal arc
 * doesn't leave a visible gap at the join.
 */
const redlineArcPath = computed(() => {
  const redlineAngle = valueToAngle(props.redlineThreshold)
  if (needleAngleDeg.value <= redlineAngle) return null
  return arcPath(redlineAngle - 0.3, needleAngleDeg.value)
})

// ─── Needle Geometry ──────────────────────────────────────────────────────────
//
// The needle is drawn pointing UPWARD (at 0° / 12 o'clock) in its local space.
// The <g> transform rotates it to the correct angle.
// This makes the math clean and the rotation intuitive.

const NEEDLE_LENGTH  = R - TRACK_WIDTH / 2 - 4  // tip reaches inner edge of arc
const NEEDLE_WIDTH   = 4    // half-width at widest point
const NEEDLE_TAIL    = 22   // tail length past center

/** Needle polygon points (pointing up, centered at origin, rotated via transform) */
const needlePoints = computed(() => {
  // tip (up), right base, left base
  const tip   = `${CX},${CY - NEEDLE_LENGTH}`
  const right = `${CX + NEEDLE_WIDTH},${CY + NEEDLE_TAIL}`
  const left  = `${CX - NEEDLE_WIDTH},${CY + NEEDLE_TAIL}`
  return `${tip} ${right} ${left}`
})

const needleBasePoints = computed(() => {
  const r = HUB_RADIUS + 2
  return `${CX},${CY + NEEDLE_TAIL + 4} ${CX - r},${CY + r} ${CX + r},${CY + r}`
})

// ─── Needle Shadow Color ──────────────────────────────────────────────────────
//
// Darken the needle color by converting hex → HSL → reduce L, add alpha.

const needleShadowColor = computed(() => {
  const hex = props.needleColor.replace('#', '')
  const r = parseInt(hex.substring(0, 2), 16)
  const g = parseInt(hex.substring(2, 4), 16)
  const b = parseInt(hex.substring(4, 6), 16)
  return `rgba(${Math.floor(r * 0.4)}, ${Math.floor(g * 0.4)}, ${Math.floor(b * 0.4)}, 0.8)`
})

// ─── Tick Marks ───────────────────────────────────────────────────────────────

/** Major ticks at each integer from min → max */
const ticks = computed(() => {
  const result = []
  for (let v = props.min; v <= props.max; v++) {
    const angle   = valueToAngle(v)
    const rad     = (angle * Math.PI) / 180
    const outerX  = CX + TICK_OUTER * Math.cos(rad)
    const outerY  = CY + TICK_OUTER * Math.sin(rad)
    const innerX  = CX + TICK_INNER * Math.cos(rad)
    const innerY  = CY + TICK_INNER * Math.sin(rad)
    const labelX  = CX + LABEL_DIST * Math.cos(rad)
    const labelY  = CY + LABEL_DIST * Math.sin(rad)
    result.push({
      label: String(v),
      angle,
      outerX, outerY,
      innerX, innerY,
      labelX, labelY,
      isRedline: v >= props.redlineThreshold,
    })
  }
  return result
})

/** Minor ticks: 5 subdivisions between each major tick */
const minorTicks = computed(() => {
  const result = []
  const steps  = props.max - props.min
  const minorCount = 5
  for (let i = 0; i < steps; i++) {
    for (let j = 1; j < minorCount; j++) {
      const v     = props.min + i + j / minorCount
      const angle = valueToAngle(v)
      const rad   = (angle * Math.PI) / 180
      result.push({
        angle,
        outerX: CX + MINOR_TICK_OUTER * Math.cos(rad),
        outerY: CY + MINOR_TICK_OUTER * Math.sin(rad),
        innerX: CX + MINOR_TICK_INNER * Math.cos(rad),
        innerY: CY + MINOR_TICK_INNER * Math.sin(rad),
      })
    }
  }
  return result
})
</script>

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
  filter: drop-shadow(inset 0 0 20px rgba(0, 0, 0, 0.5));
}
</style>