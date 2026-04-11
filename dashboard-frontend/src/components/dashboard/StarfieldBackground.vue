<!--
  StarfieldBackground.vue  ·  Optimised Canvas 2D (Option A)
  ─────────────────────────────────────────────────────────────
  Perspective projection works identically to the original (see header in git
  history).  All changes are purely in how data is stored and submitted to the
  canvas API.

  Optimisations applied
  ─────────────────────
  1. Float32Array star pool (4 parallel typed arrays: x / y / z / pz).
     – Cache-friendly layout, zero per-frame GC.

  2. Inlined perspective math.
     – No project() call, no return-object allocation per star.

  3. shadowBlur removed entirely.
     – Replaced by a batched faint circle (pure fill).  shadowBlur forces a
       GPU compositing layer reset on every call — the single most expensive
       Canvas 2D operation.

  4. createLinearGradient() per star removed.
     – Replaced by flat-colour lines whose opacity is set via globalAlpha on
       the whole batch.

  5. Bucket-batched rendering.
     – Stars are sorted into depth buckets during the update pass, then each
       bucket is drawn with a single fill() or stroke() call:
         · dots  → 8  fill()   calls  (was N ≈ 350)
         · glows → 4  fill()   calls  (was N ≈ 190)
         · streaks → 4 stroke() calls (was N ≈ 350)
       Total draw calls per frame: 16  (was ~1 050)

  6. Per-frame string construction eliminated.
     – All colour strings are module-level constants; alpha variation is
       handled entirely through globalAlpha.

  7. Canvas context cached once; created with { alpha: false } so the browser
     skips the DOM-compositor alpha-blend step for this element.

  8. DPR capped at 1.5 — tablets rarely benefit from a full 2× background.

  9. Streaks skipped below a minimum speed threshold.
-->

<script setup>
import { ref, onMounted, onUnmounted } from 'vue'

// ─── Props ────────────────────────────────────────────────────────────────────

const props = defineProps({
  /** 0 = frozen, 100 = full warp.  Read raw every frame — instantly reactive. */
  interactiveSpeed: { type: Number, default: 50 },
  /** Number of stars in the field. */
  starCount:        { type: Number, default: 350 },
})

// ─── Canvas reference ─────────────────────────────────────────────────────────

const canvasRef = ref(null)

// ─── Scene constants ──────────────────────────────────────────────────────────

const FOCAL          = 300
const Z_MAX          = 1500
const Z_MIN          = 1

// Bucket counts for batched rendering
const DOT_BUCKETS    = 8
const GLOW_BUCKETS   = 4
const STREAK_BUCKETS = 4

// Per-bucket visual properties for streaks (index 0 = farthest, 3 = nearest)
const STREAK_WIDTHS = [0.4, 0.7, 1.1, 1.8]   // lineWidth per bucket
const STREAK_ALPHAS = [0.10, 0.22, 0.38, 0.55] // globalAlpha per bucket

// Pre-built colour strings — zero string allocation per frame
const DOT_COLOR    = '#d9e8ff'
const GLOW_COLOR   = '#a0c8ff'
const STREAK_COLOR = '#c8dcff'

// ─── Pre-allocated buffers ────────────────────────────────────────────────────
// Sized once in resize(), never reallocated during animation.

// Star state
let starX  = new Float32Array(0)
let starY  = new Float32Array(0)
let starZ  = new Float32Array(0)
let starPZ = new Float32Array(0)   // z value from the previous frame

// Dot batches   [DOT_BUCKETS × starCount]
let dotBX = /** @type {Float32Array[]} */ ([])
let dotBY = /** @type {Float32Array[]} */ ([])
let dotBR = /** @type {Float32Array[]} */ ([])
let dotBN = new Int32Array(DOT_BUCKETS)

// Glow batches  [GLOW_BUCKETS × starCount]
let gloBX = /** @type {Float32Array[]} */ ([])
let gloBY = /** @type {Float32Array[]} */ ([])
let gloBR = /** @type {Float32Array[]} */ ([])
let gloBN = new Int32Array(GLOW_BUCKETS)

// Streak batches [STREAK_BUCKETS × starCount]  (prev + cur screen positions)
let strPX = /** @type {Float32Array[]} */ ([])
let strPY = /** @type {Float32Array[]} */ ([])
let strCX = /** @type {Float32Array[]} */ ([])
let strCY = /** @type {Float32Array[]} */ ([])
let strBN = new Int32Array(STREAK_BUCKETS)

// ─── Runtime state ────────────────────────────────────────────────────────────

let ctx     = null   // cached CanvasRenderingContext2D (alpha: false)
let starN   = 0
let canvasW = 0
let canvasH = 0
let dpr     = 1
let rafId   = null

// ─── Buffer helpers ───────────────────────────────────────────────────────────

function rand(lo, hi) { return Math.random() * (hi - lo) + lo }

function allocBuffers(n) {
  starX  = new Float32Array(n)
  starY  = new Float32Array(n)
  starZ  = new Float32Array(n)
  starPZ = new Float32Array(n)

  dotBX  = Array.from({ length: DOT_BUCKETS    }, () => new Float32Array(n))
  dotBY  = Array.from({ length: DOT_BUCKETS    }, () => new Float32Array(n))
  dotBR  = Array.from({ length: DOT_BUCKETS    }, () => new Float32Array(n))
  dotBN  = new Int32Array(DOT_BUCKETS)

  gloBX  = Array.from({ length: GLOW_BUCKETS   }, () => new Float32Array(n))
  gloBY  = Array.from({ length: GLOW_BUCKETS   }, () => new Float32Array(n))
  gloBR  = Array.from({ length: GLOW_BUCKETS   }, () => new Float32Array(n))
  gloBN  = new Int32Array(GLOW_BUCKETS)

  strPX  = Array.from({ length: STREAK_BUCKETS }, () => new Float32Array(n))
  strPY  = Array.from({ length: STREAK_BUCKETS }, () => new Float32Array(n))
  strCX  = Array.from({ length: STREAK_BUCKETS }, () => new Float32Array(n))
  strCY  = Array.from({ length: STREAK_BUCKETS }, () => new Float32Array(n))
  strBN  = new Int32Array(STREAK_BUCKETS)
}

// ─── Star initialisation ──────────────────────────────────────────────────────

function initStars(hw, hh) {
  for (let i = 0; i < starN; i++) {
    starX[i]  = rand(-hw, hw)
    starY[i]  = rand(-hh, hh)
    const z   = rand(Z_MIN, Z_MAX)
    starZ[i]  = z
    starPZ[i] = z
  }
}

function respawnStar(i, hw, hh) {
  starX[i]  = rand(-hw, hw)
  starY[i]  = rand(-hh, hh)
  // Always place recycled stars in the far half so they ease in gradually.
  const z   = rand(Z_MAX * 0.6, Z_MAX)
  starZ[i]  = z
  starPZ[i] = z
}

// ─── Resize ───────────────────────────────────────────────────────────────────

function resize() {
  const canvas = canvasRef.value
  if (!canvas) return

  // Obtain (or reuse) the context.  alpha:false lets the browser skip
  // compositing this canvas with what is behind it in the DOM.
  if (!ctx) ctx = canvas.getContext('2d', { alpha: false })

  // Cap DPR at 1.5 — a tablet background does not need full 2× rasterisation.
  dpr     = Math.min(window.devicePixelRatio || 1, 1.5)
  canvasW = canvas.clientWidth
  canvasH = canvas.clientHeight
  canvas.width  = Math.round(canvasW * dpr)
  canvas.height = Math.round(canvasH * dpr)

  starN = props.starCount
  allocBuffers(starN)
  initStars(canvasW / 2, canvasH / 2)
}

// ─── Render loop ──────────────────────────────────────────────────────────────

function draw() {
  if (!ctx) return

  const cx        = canvasW / 2
  const cy        = canvasH / 2
  const dz        = props.interactiveSpeed * 0.1
  const doStreaks = props.interactiveSpeed > 8   // skip streak math when nearly stopped

  ctx.setTransform(dpr, 0, 0, dpr, 0, 0)
  ctx.fillStyle = '#05060f'
  ctx.fillRect(0, 0, canvasW, canvasH)

  // Reset batch counters (typed-array fill is very fast)
  dotBN.fill(0)
  gloBN.fill(0)
  strBN.fill(0)

  // ── Update + classify ─────────────────────────────────────────────────────
  //
  // One pass over all stars.  Each visible star is placed into the appropriate
  // depth bucket for the dot, glow, and streak render passes that follow.
  // No temporary objects are created — all intermediate values are local scalars.

  for (let i = 0; i < starN; i++) {
    starPZ[i] = starZ[i]
    starZ[i] -= dz

    if (starZ[i] <= Z_MIN) {
      respawnStar(i, cx, cy)
      continue
    }

    // ── Perspective projection (inlined — no function call, no object) ────────
    //   screenX = x / z * FOCAL + centreX
    //   screenY = y / z * FOCAL + centreY
    const scale = FOCAL / starZ[i]
    const sx    = starX[i] * scale + cx
    const sy    = starY[i] * scale + cy

    if (sx < 0 || sx > canvasW || sy < 0 || sy > canvasH) {
      respawnStar(i, cx, cy)
      continue
    }

    // depth: 0 = at the far plane (dim, tiny), 1 = at the camera (bright, large)
    const depth  = 1 - starZ[i] / Z_MAX
    const radius = depth * 2.8 < 0.3 ? 0.3 : depth * 2.8

    // ── Dot bucket ─────────────────────────────────────────────────────────
    const db = (depth * DOT_BUCKETS) | 0
    const dn = dotBN[db]
    dotBX[db][dn] = sx
    dotBY[db][dn] = sy
    dotBR[db][dn] = radius
    dotBN[db] = dn + 1

    // ── Glow bucket (close stars only — skip the dim majority) ────────────
    if (depth > 0.45) {
      // Re-map [0.45, 1.0] → [0, 1] so the bucket range covers the full glow region.
      const gNorm = (depth - 0.45) * (1 / 0.55)
      const gb    = Math.min(GLOW_BUCKETS - 1, (gNorm * GLOW_BUCKETS) | 0)
      const gn    = gloBN[gb]
      gloBX[gb][gn] = sx
      gloBY[gb][gn] = sy
      gloBR[gb][gn] = radius
      gloBN[gb] = gn + 1
    }

    // ── Streak bucket ──────────────────────────────────────────────────────
    if (doStreaks && depth > 0.1) {
      const pscale = FOCAL / starPZ[i]
      const psx    = starX[i] * pscale + cx
      const psy    = starY[i] * pscale + cy
      const sdx    = sx - psx
      const sdy    = sy - psy
      if (sdx * sdx + sdy * sdy >= 0.16) {   // skip sub-pixel streaks (< 0.4 px)
        const sb = Math.min(STREAK_BUCKETS - 1, (depth * STREAK_BUCKETS) | 0)
        const sn = strBN[sb]
        strPX[sb][sn] = psx;  strPY[sb][sn] = psy
        strCX[sb][sn] = sx;   strCY[sb][sn] = sy
        strBN[sb] = sn + 1
      }
    }
  }

  // ── Streak pass — 4 stroke() calls total ─────────────────────────────────
  //
  // No gradient objects.  Each bucket gets one globalAlpha + lineWidth,
  // then all its streaks are emitted into a single path and stroked at once.
  if (doStreaks) {
    ctx.strokeStyle = STREAK_COLOR
    for (let b = 0; b < STREAK_BUCKETS; b++) {
      const n = strBN[b]
      if (n === 0) continue
      ctx.globalAlpha = STREAK_ALPHAS[b]
      ctx.lineWidth   = STREAK_WIDTHS[b]
      const px = strPX[b],  py = strPY[b]
      const scx = strCX[b], scy = strCY[b]
      ctx.beginPath()
      for (let j = 0; j < n; j++) {
        ctx.moveTo(px[j],  py[j])
        ctx.lineTo(scx[j], scy[j])
      }
      ctx.stroke()
    }
  }

  // ── Glow pass — 4 fill() calls total (NO shadowBlur) ─────────────────────
  //
  // A slightly larger, very faint circle replaces the GPU-expensive shadowBlur.
  // shadowBlur forces the browser to run a full blur/composite pass for every
  // call; a plain filled circle costs only rasterisation.
  ctx.fillStyle = GLOW_COLOR
  for (let b = 0; b < GLOW_BUCKETS; b++) {
    const n = gloBN[b]
    if (n === 0) continue
    ctx.globalAlpha = ((b + 1) / GLOW_BUCKETS) * 0.35
    const gx = gloBX[b], gy = gloBY[b], gr = gloBR[b]
    ctx.beginPath()
    for (let j = 0; j < n; j++) {
      const r = gr[j] * 3.5
      ctx.moveTo(gx[j] + r, gy[j])
      ctx.arc(gx[j], gy[j], r, 0, Math.PI * 2)
    }
    ctx.fill()
  }

  // ── Dot pass — 8 fill() calls total ──────────────────────────────────────
  //
  // All stars sharing the same depth bucket are batched into one beginPath /
  // fill() call.  We use moveTo(sx + r, sy) before each arc() to start a new
  // sub-path so arcs are not connected by stray lines.
  ctx.fillStyle = DOT_COLOR
  for (let b = 0; b < DOT_BUCKETS; b++) {
    const n = dotBN[b]
    if (n === 0) continue
    ctx.globalAlpha = (b + 1) / DOT_BUCKETS
    const dx = dotBX[b], dy = dotBY[b], dr = dotBR[b]
    ctx.beginPath()
    for (let j = 0; j < n; j++) {
      const r = dr[j]
      ctx.moveTo(dx[j] + r, dy[j])
      ctx.arc(dx[j], dy[j], r, 0, Math.PI * 2)
    }
    ctx.fill()
  }

  ctx.globalAlpha = 1
  rafId = requestAnimationFrame(draw)
}

// ─── Lifecycle ────────────────────────────────────────────────────────────────

const ro = new ResizeObserver(resize)

onMounted(() => {
  resize()
  ro.observe(canvasRef.value)
  draw()
})

onUnmounted(() => {
  cancelAnimationFrame(rafId)
  ro.disconnect()
})
</script>

<template>
  <canvas
      ref="canvasRef"
      class="starfield-canvas"
      aria-hidden="true"
  />
</template>

<style scoped>
.starfield-canvas {
  display:        block;
  position:       absolute;
  inset:          0;
  width:          100%;
  height:         100%;
  pointer-events: none;
  z-index:        0;
}
</style>

