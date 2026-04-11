<!--
  StarfieldBackgroundGL.vue  ·  Option B — PixiJS WebGL renderer
  ─────────────────────────────────────────────────────────────────
  Perspective-projection physics identical to Option A.
  All rendering submitted to the GPU via PixiJS's WebGL pipeline.

  Architecture
  ────────────
  PixiJS Application (WebGL2, autoDensity, 60 fps cap)
    ├── Graphics  — streak lines   (4 stroke() calls per frame)
    └── ParticleContainer          — 250 Particle objects, ONE texture
                                   → single WebGL draw call

  Why Particle and not Sprite
  ───────────────────────────
  ParticleContainer in PixiJS v8 is built exclusively for the Particle class.
  Passing Sprite objects to addParticle() silently bypasses the particle
  property-tracking pipeline, so alpha / scale mutations are never uploaded
  to the GPU buffer.  Using Particle objects fixes this.

  Total WebGL draw calls per frame: 5  (4 streak buckets + 1 particle batch)
-->

<script setup>
import { ref, onMounted, onUnmounted } from 'vue'
import { Application, Particle, Texture, ParticleContainer, Graphics } from 'pixi.js'

// ─── Props ────────────────────────────────────────────────────────────────────

const props = defineProps({
  /** 0 = frozen, 100 = full warp.  Read raw every frame — instantly reactive. */
  interactiveSpeed: { type: Number, default: 50 },
  /** Number of stars rendered simultaneously. */
  starCount:        { type: Number, default: 250 },
})

// ─── Container reference ──────────────────────────────────────────────────────

const containerRef = ref(null)

// ─── Scene constants ──────────────────────────────────────────────────────────

const FOCAL          = 300
const Z_MAX          = 1500
const Z_MIN          = 1
const STREAK_BUCKETS = 4

const STREAK_WIDTHS = [0.4, 0.7, 1.1, 1.8]
const STREAK_ALPHAS = [0.10, 0.22, 0.38, 0.55]

// ─── Star physics — parallel Float32Arrays ────────────────────────────────────

let starX  = new Float32Array(0)
let starY  = new Float32Array(0)
let starZ  = new Float32Array(0)
let starPZ = new Float32Array(0)

// Streak batches [STREAK_BUCKETS × starCount]
let strPX = /** @type {Float32Array[]} */ ([])
let strPY = /** @type {Float32Array[]} */ ([])
let strCX = /** @type {Float32Array[]} */ ([])
let strCY = /** @type {Float32Array[]} */ ([])
let strBN = new Int32Array(STREAK_BUCKETS)

// ─── PixiJS state ─────────────────────────────────────────────────────────────

/** @type {Application|null} */      let app           = null
/** @type {Particle[]} */            let starParticles = []
/** @type {Graphics|null} */         let streakGfx     = null
/** @type {Texture|null} */          let starTex       = null
let starN = 0

// Cached viewport dims — set in resize() to avoid DOM reads inside tick()
let vpW = 0, vpH = 0, vpCX = 0, vpCY = 0

// Avoid calling streakGfx.clear() on frames where nothing was drawn
let streaksDirty = false

// ─── Helpers ──────────────────────────────────────────────────────────────────

function rand(lo, hi) { return Math.random() * (hi - lo) + lo }

// ─── Star glow texture ────────────────────────────────────────────────────────
// One 32×32 radial-gradient canvas → single GPU Texture shared by all particles.
// The gradient bakes the star core + halo so no separate glow pass is needed.

function createStarTexture() {
  const SIZE = 32
  const oc   = document.createElement('canvas')
  oc.width = oc.height = SIZE
  const c2d = oc.getContext('2d')
  const half = SIZE / 2
  const grad = c2d.createRadialGradient(half, half, 0, half, half, half)
  grad.addColorStop(0.00, 'rgba(245, 248, 255, 1.00)')
  grad.addColorStop(0.18, 'rgba(215, 232, 255, 0.95)')
  grad.addColorStop(0.40, 'rgba(175, 210, 255, 0.45)')
  grad.addColorStop(0.70, 'rgba(130, 185, 255, 0.10)')
  grad.addColorStop(1.00, 'rgba(100, 160, 255, 0.00)')
  c2d.fillStyle = grad
  c2d.fillRect(0, 0, SIZE, SIZE)
  return Texture.from(oc)
}

// ─── Buffer allocation ────────────────────────────────────────────────────────

function allocBuffers(n) {
  starX  = new Float32Array(n)
  starY  = new Float32Array(n)
  starZ  = new Float32Array(n)
  starPZ = new Float32Array(n)

  strPX = Array.from({ length: STREAK_BUCKETS }, () => new Float32Array(n))
  strPY = Array.from({ length: STREAK_BUCKETS }, () => new Float32Array(n))
  strCX = Array.from({ length: STREAK_BUCKETS }, () => new Float32Array(n))
  strCY = Array.from({ length: STREAK_BUCKETS }, () => new Float32Array(n))
  strBN = new Int32Array(STREAK_BUCKETS)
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
  const z   = rand(Z_MAX * 0.6, Z_MAX)
  starZ[i]  = z
  starPZ[i] = z
}

// ─── Resize ───────────────────────────────────────────────────────────────────

function resize() {
  if (!app || !containerRef.value) return
  const el = containerRef.value
  vpW  = el.clientWidth
  vpH  = el.clientHeight
  vpCX = vpW / 2
  vpCY = vpH / 2
  app.renderer.resize(vpW, vpH)
  initStars(vpCX, vpCY)
}

// ─── Ticker ───────────────────────────────────────────────────────────────────

function tick() {
  if (!app) return

  const cx = vpCX, cy = vpCY, w = vpW, h = vpH
  const speed     = props.interactiveSpeed
  const dz        = speed * 0.1
  const doStreaks = speed > 8

  strBN.fill(0)

  // ── Update + classify ───────────────────────────────────────────────────────
  for (let i = 0; i < starN; i++) {
    starPZ[i] = starZ[i]
    starZ[i] -= dz

    const p = starParticles[i]

    if (starZ[i] <= Z_MIN) {
      respawnStar(i, cx, cy)
      p.alpha = 0
      continue
    }

    // Perspective projection (inlined — no allocation)
    //   screenX = x / z * FOCAL + centreX
    const scale = FOCAL / starZ[i]
    const sx    = starX[i] * scale + cx
    const sy    = starY[i] * scale + cy

    if (sx < 0 || sx > w || sy < 0 || sy > h) {
      respawnStar(i, cx, cy)
      p.alpha = 0
      continue
    }

    const depth = 1 - starZ[i] / Z_MAX
    const s     = Math.max(0.02, depth * 0.625)

    p.x      = sx
    p.y      = sy
    p.scaleX = s
    p.scaleY = s
    p.alpha  = 0.07 + depth * 0.93

    // Streak bucket classification
    if (doStreaks && depth > 0.1) {
      const pscale = FOCAL / starPZ[i]
      const psx    = starX[i] * pscale + cx
      const psy    = starY[i] * pscale + cy
      const sdx    = sx - psx
      const sdy    = sy - psy
      if (sdx * sdx + sdy * sdy >= 0.16) {
        const sb = Math.min(STREAK_BUCKETS - 1, (depth * STREAK_BUCKETS) | 0)
        const sn = strBN[sb]
        strPX[sb][sn] = psx;  strPY[sb][sn] = psy
        strCX[sb][sn] = sx;   strCY[sb][sn] = sy
        strBN[sb] = sn + 1
      }
    }
  }

  // ── Streak rendering — 4 stroke() calls ─────────────────────────────────────
  if (streaksDirty) {
    streakGfx.clear()
    streaksDirty = false
  }
  if (doStreaks) {
    for (let b = 0; b < STREAK_BUCKETS; b++) {
      const n = strBN[b]
      if (n === 0) continue
      const px = strPX[b], py = strPY[b]
      const scx = strCX[b], scy = strCY[b]
      for (let j = 0; j < n; j++) {
        streakGfx.moveTo(px[j],  py[j])
        streakGfx.lineTo(scx[j], scy[j])
      }
      streakGfx.stroke({ color: 0xc8dcff, alpha: STREAK_ALPHAS[b], width: STREAK_WIDTHS[b] })
      streaksDirty = true
    }
  }
}

// ─── Lifecycle ────────────────────────────────────────────────────────────────

const ro = new ResizeObserver(resize)

onMounted(async () => {
  const el  = containerRef.value
  vpW  = el.clientWidth
  vpH  = el.clientHeight
  vpCX = vpW / 2
  vpCY = vpH / 2
  const dpr = Math.min(window.devicePixelRatio || 1, 1.5)

  app = new Application()
  await app.init({
    width:           vpW,
    height:          vpH,
    backgroundColor: 0x05060f,
    backgroundAlpha: 1,
    antialias:       false,
    resolution:      dpr,
    autoDensity:     true,
  })

  app.ticker.maxFPS = 60

  Object.assign(app.canvas.style, {
    position: 'absolute', inset: '0', width: '100%', height: '100%',
  })
  el.appendChild(app.canvas)

  // ── Scene graph ───────────────────────────────────────────────────────────
  streakGfx = new Graphics()
  app.stage.addChild(streakGfx)

  starTex = createStarTexture()
  const starContainer = new ParticleContainer(props.starCount, {
    position: true, scale: true, alpha: true, rotation: false, tint: false,
  })
  app.stage.addChild(starContainer)

  starN = props.starCount
  allocBuffers(starN)
  initStars(vpCX, vpCY)

  // Create Particle objects — the correct type for v8 ParticleContainer.
  // Particle tracks x/y/scaleX/scaleY/alpha directly in the GPU upload buffer.
  starParticles = []
  for (let i = 0; i < starN; i++) {
    const p = new Particle({ texture: starTex })
    p.anchorX = 0.5
    p.anchorY = 0.5
    p.alpha   = 0   // transparent until first tick sets the correct depth alpha
    starContainer.addParticle(p)
    starParticles.push(p)
  }

  app.ticker.add(tick)
  ro.observe(el)
})

onUnmounted(() => {
  ro.disconnect()
  if (app) {
    app.ticker.remove(tick)
    app.destroy(true, { children: true, texture: false })
    app = null
  }
  starTex?.destroy()
  starTex       = null
  starParticles = []
  streakGfx     = null
})
</script>

<template>
  <!--
    PixiJS creates its own <canvas> and appends it to this div in onMounted.
    The div itself is the sizing anchor; the inner canvas tracks it via CSS.
  -->
  <div
      ref="containerRef"
      class="starfield-gl"
      aria-hidden="true"
  />
</template>

<style scoped>
.starfield-gl {
  display:        block;
  position:       absolute;
  inset:          0;
  width:          100%;
  height:         100%;
  pointer-events: none;
  z-index:        0;
  overflow:       hidden;   /* clip the PixiJS canvas to the parent bounds */
}
</style>

