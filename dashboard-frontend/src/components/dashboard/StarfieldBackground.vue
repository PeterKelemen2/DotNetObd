<!--
  StarfieldBackground.vue
  ──────────────────────
  A canvas-based, 3-D perspective starfield that simulates flying through space.

  How it works
  ────────────
  Every star lives in a 3-D coordinate space (x, y, z) centred on the canvas
  origin.  Each animation frame we push the star toward the "camera" by
  decreasing its z value.  We then project the 3-D position onto the 2-D
  canvas with classic perspective division:

      screenX = (x / z) * FOCAL_LENGTH  +  centreX
      screenY = (y / z) * FOCAL_LENGTH  +  centreY

  Because the divisor (z) shrinks every frame, the projected screen position
  drifts away from the centre — exactly the outward "warp" motion you see.
  Simultaneously, the scale factor  (FOCAL_LENGTH / z)  grows, so the star's
  apparent radius and brightness increase as it approaches.

  Motion streaks are drawn from the previous projected position to the current
  one, giving depth cues that are automatically proportional to speed and
  proximity: close, fast-moving stars produce long streaks while distant stars
  are still pinpoints.

  Speed control
  ─────────────
  `interactiveSpeed` maps linearly to the z-decrement per frame (dz).
  At speed 0 the field is frozen; at speed 100 the traversal is rapid.
  Because the prop is read raw every frame (no snapshot), Vue's reactivity
  makes speed changes take effect immediately without restarting the loop.
-->

<script setup>
import { ref, onMounted, onUnmounted } from 'vue'

// ─── Props ────────────────────────────────────────────────────────────────────

const props = defineProps({
  /**
   * Forward speed of the camera.  Drives how many z-units are consumed per
   * animation frame.  0 = stopped, 100 = full warp.
   * Reactive: changes are picked up on the very next frame.
   */
  interactiveSpeed: { type: Number, default: 50 },

  /** Total number of stars rendered simultaneously. */
  starCount: { type: Number, default: 700 },
})

// ─── Canvas reference ─────────────────────────────────────────────────────────

const canvasRef = ref(null)

// ─── 3-D scene constants ──────────────────────────────────────────────────────

/**
 * Perspective focal length (px).  Increasing it brings the "vanishing point"
 * closer and makes stars spread outward more sharply.
 */
const FOCAL = 300

/** Far clipping plane: stars are spawned anywhere between Z_MIN and Z_MAX. */
const Z_MAX = 1500

/** Near clipping plane: stars that cross this are recycled to the far plane. */
const Z_MIN = 1

// ─── Runtime state (plain JS — no need for reactivity) ────────────────────────

/** @type {Array<{ x: number, y: number, z: number, pz: number }>} */
let stars   = []
let canvasW = 0
let canvasH = 0
let dpr     = 1
let rafId   = null

// ─── Star initialisation ──────────────────────────────────────────────────────

function rand(lo, hi) {
  return Math.random() * (hi - lo) + lo
}

/**
 * Creates one star.
 *
 * @param {number} halfW   Half the canvas CSS width  (x spread)
 * @param {number} halfH   Half the canvas CSS height (y spread)
 * @param {boolean} forceDistant  When true, z is placed in the far third of
 *                                the depth range so recycled stars ease in
 *                                gradually rather than snapping in close.
 */
function spawnStar(halfW, halfH, forceDistant = false) {
  const z = forceDistant
    ? rand(Z_MAX * 0.6, Z_MAX)
    : rand(Z_MIN,       Z_MAX)

  return {
    x:  rand(-halfW, halfW),
    y:  rand(-halfH, halfH),
    z,
    pz: z,   // previous z; equals current on first frame so streak = 0
  }
}

function initStars() {
  const hw = canvasW / 2
  const hh = canvasH / 2
  stars = Array.from({ length: props.starCount }, () => spawnStar(hw, hh, false))
}

// ─── Canvas resize ────────────────────────────────────────────────────────────

function resize() {
  const canvas = canvasRef.value
  if (!canvas) return

  dpr     = window.devicePixelRatio || 1
  canvasW = canvas.clientWidth
  canvasH = canvas.clientHeight

  // Physical pixel dimensions for sharp rendering on HiDPI screens
  canvas.width  = canvasW * dpr
  canvas.height = canvasH * dpr

  // Re-populate so stars fill the new dimensions correctly
  initStars()
}

// ─── Perspective projection ───────────────────────────────────────────────────

/**
 * Projects a 3-D point (centred at origin) onto the 2-D canvas.
 *
 *   sx = x / z * FOCAL + centreX
 *   sy = y / z * FOCAL + centreY
 *
 * The returned `s` (scale) is FOCAL/z — used to derive the star's radius.
 */
function project(x, y, z, cx, cy) {
  const s = FOCAL / z
  return { sx: x * s + cx, sy: y * s + cy, s }
}

// ─── Render loop ──────────────────────────────────────────────────────────────

function draw() {
  const canvas = canvasRef.value
  if (!canvas) return

  const ctx = canvas.getContext('2d')
  const cx  = canvasW / 2
  const cy  = canvasH / 2

  // Map the canvas coordinate system to physical pixels so all measurements
  // below stay in CSS pixels (easier to reason about).
  ctx.setTransform(dpr, 0, 0, dpr, 0, 0)

  // ── Background ──────────────────────────────────────────────────────────────
  ctx.fillStyle = '#05060f'
  ctx.fillRect(0, 0, canvasW, canvasH)

  // ── Per-frame z-decrement driven by the reactive prop ──────────────────────
  //    At speed 0   → dz = 0   (frozen)
  //    At speed 50  → dz = 5   (a star traverses full depth in ~5 s at 60 fps)
  //    At speed 100 → dz = 10  (~2.5 s traversal)
  const dz = props.interactiveSpeed * 0.1

  // ── Update + draw each star ─────────────────────────────────────────────────
  for (let i = 0; i < stars.length; i++) {
    const star = stars[i]

    // Save the z from the previous frame so we can draw a streak
    star.pz = star.z

    // Move toward the camera
    star.z -= dz

    // Recycle when the star passes the near plane
    if (star.z <= Z_MIN) {
      stars[i] = spawnStar(cx, cy, true)
      continue
    }

    // Project both positions
    const cur  = project(star.x, star.y, star.z,  cx, cy)
    const prev = project(star.x, star.y, star.pz, cx, cy)

    // Cull stars whose current position left the viewport
    if (cur.sx < 0 || cur.sx > canvasW || cur.sy < 0 || cur.sy > canvasH) {
      stars[i] = spawnStar(cx, cy, true)
      continue
    }

    // Depth factor: 0 at the far plane → 1 right in front of the camera
    const depth  = 1 - star.z / Z_MAX
    const radius = Math.max(0.3, depth * 2.8)
    const alpha  = 0.08 + depth * 0.92

    // ── Motion streak (from previous projected position to current) ──────────
    //    Length grows naturally: close stars (low z, high 1/z) move further
    //    across the screen each frame, producing longer streaks at no extra cost.
    const sdx = cur.sx - prev.sx
    const sdy = cur.sy - prev.sy
    const streakLen = Math.sqrt(sdx * sdx + sdy * sdy)

    if (streakLen > 0.4) {
      const grad = ctx.createLinearGradient(prev.sx, prev.sy, cur.sx, cur.sy)
      grad.addColorStop(0, `rgba(200,220,255,0)`)                    // tail: transparent
      grad.addColorStop(1, `rgba(200,220,255,${(alpha * 0.75).toFixed(3)})`)  // head: bright

      ctx.beginPath()
      ctx.moveTo(prev.sx, prev.sy)
      ctx.lineTo(cur.sx,  cur.sy)
      ctx.strokeStyle = grad
      ctx.lineWidth   = radius * 0.75
      ctx.stroke()
    }

    // ── Star dot ─────────────────────────────────────────────────────────────
    // Apply a soft glow only for stars that are visibly close (depth > 0.45).
    // Shadow blur is expensive, so we skip it for the majority of dim, distant stars.
    if (depth > 0.45) {
      ctx.shadowBlur  = radius * 5
      ctx.shadowColor = `rgba(160,200,255,${(alpha * 0.45).toFixed(3)})`
    }

    ctx.beginPath()
    ctx.arc(cur.sx, cur.sy, radius, 0, Math.PI * 2)
    ctx.fillStyle = `rgba(218,232,255,${alpha.toFixed(3)})`
    ctx.fill()

    // Always reset shadow so it doesn't bleed onto other drawing calls
    ctx.shadowBlur = 0
  }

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
  <!--
    The canvas fills its parent.  The parent must have a defined size
    (position: relative; width/height) for the 100% CSS to take effect.
    aria-hidden keeps screen readers from announcing a decorative canvas.
  -->
  <canvas
      ref="canvasRef"
      class="starfield-canvas"
      aria-hidden="true"
  />
</template>

<style scoped>
.starfield-canvas {
  /* Fill the positioned parent completely */
  display:  block;
  position: absolute;
  inset:    0;
  width:    100%;
  height:   100%;

  /* Decorative only — do not intercept pointer events */
  pointer-events: none;

  /* Sit below all other content */
  z-index: 0;
}
</style>

