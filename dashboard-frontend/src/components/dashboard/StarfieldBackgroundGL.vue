<!--
  StarfieldBackgroundGL.vue  ·  Option B — PixiJS WebGL renderer
  ─────────────────────────────────────────────────────────────────
  Identical perspective-projection physics to Option A, but the GPU submission
  pipeline is completely different.

  Architecture
  ────────────
  ┌─────────────────────────────────────────────────────────────┐
  │  PixiJS Application  (WebGL2 renderer, autoDensity)        │
  │  ┌─────────────────────────────────────────────────────┐   │
  │  │ Graphics  — streaks  (4 stroke() calls per frame)   │   │
  │  ├─────────────────────────────────────────────────────┤   │
  │  │ Container — 350 Sprites, all sharing ONE texture     │   │
  │  │            → PixiJS batch renderer merges into       │   │
  │  │              a SINGLE WebGL draw call                │   │
  │  └─────────────────────────────────────────────────────┘   │
  └─────────────────────────────────────────────────────────────┘

  Total WebGL draw calls per frame: 5  (4 streak buckets + 1 sprite batch)
  Compare: Option A Canvas 2D = 16, original = ~1 050

  Star texture
  ────────────
  A 32×32 radial-gradient circle is drawn once on an offscreen Canvas and
  uploaded to the GPU as a single Texture.  The gradient encodes both the
  bright star core AND the soft glow halo, so no separate glow pass is needed.
  Depth scaling is achieved by changing sprite.scale; the halo grows and
  shrinks naturally with the star.

  Streaks
  ───────
  Stars are sorted into 4 depth buckets during the update pass (same as
  Option A).  Each bucket's paths are emitted into a single Graphics path,
  then stroke() is called once — 4 stroke() calls total.
-->

<script setup>
import { ref, onMounted, onUnmounted } from 'vue'
import { Application, Sprite, Texture, Container, Graphics } from 'pixi.js'

// ─── Props ────────────────────────────────────────────────────────────────────

const props = defineProps({
  /** 0 = frozen, 100 = full warp.  Read raw every frame — instantly reactive. */
  interactiveSpeed: { type: Number, default: 50 },
  /** Number of stars rendered simultaneously. */
  starCount:        { type: Number, default: 350 },
})

// ─── Container reference (PixiJS appends its own <canvas> here) ──────────────

const containerRef = ref(null)

// ─── Scene constants ──────────────────────────────────────────────────────────

const FOCAL          = 300
const Z_MAX          = 1500
const Z_MIN          = 1
const STREAK_BUCKETS = 4

// Per-bucket visual properties (index 0 = farthest, 3 = nearest)
const STREAK_WIDTHS = [0.4, 0.7, 1.1, 1.8]
const STREAK_ALPHAS = [0.10, 0.22, 0.38, 0.55]

// ─── Star data — parallel Float32Arrays (same cache-friendly layout as A) ────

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

// ─── PixiJS objects ───────────────────────────────────────────────────────────

/** @type {Application|null} */       let app         = null
/** @type {Sprite[]} */               let starSprites = []
/** @type {Graphics|null} */          let streakGfx   = null
/** @type {Texture|null} */           let starTex     = null
let starN = 0

// ─── Helpers ──────────────────────────────────────────────────────────────────

function rand(lo, hi) { return Math.random() * (hi - lo) + lo }

// ─── Star glow texture ────────────────────────────────────────────────────────
//
// Drawn once on a tiny offscreen Canvas, then uploaded to GPU as a Texture.
// The radial gradient encodes star core + halo in a single 32×32 image.
// Scaling the sprite controls both the apparent dot size and the glow radius
// without any extra render pass.

function createStarTexture() {
  const SIZE = 32
  const oc   = document.createElement('canvas')
  oc.width   = SIZE
  oc.height  = SIZE
  const c2d  = oc.getContext('2d')
  const half = SIZE / 2
  const grad = c2d.createRadialGradient(half, half, 0, half, half, half)
  grad.addColorStop(0.00, 'rgba(245, 248, 255, 1.00)')  // bright white-blue core
  grad.addColorStop(0.18, 'rgba(215, 232, 255, 0.95)')  // inner glow
  grad.addColorStop(0.40, 'rgba(175, 210, 255, 0.45)')  // mid glow
  grad.addColorStop(0.70, 'rgba(130, 185, 255, 0.10)')  // soft halo
  grad.addColorStop(1.00, 'rgba(100, 160, 255, 0.00)')  // transparent edge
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
  const z   = rand(Z_MAX * 0.6, Z_MAX)
  starZ[i]  = z
  starPZ[i] = z
}

// ─── Resize ───────────────────────────────────────────────────────────────────

function resize() {
  if (!app || !containerRef.value) return
  const el = containerRef.value
  const w  = el.clientWidth
  const h  = el.clientHeight
  app.renderer.resize(w, h)
  initStars(w / 2, h / 2)
}

// ─── Ticker (animation loop — called by PixiJS every frame) ──────────────────
//
// Perspective projection math is identical to Option A.  The difference is the
// output: instead of calling ctx.arc() / ctx.fill() we write into sprite
// properties and let the PixiJS batch renderer submit everything in one call.

function tick() {
  if (!app) return

  const w  = containerRef.value?.clientWidth  ?? 0
  const h  = containerRef.value?.clientHeight ?? 0
  const cx = w / 2
  const cy = h / 2
  const dz = props.interactiveSpeed * 0.1
  const doStreaks = props.interactiveSpeed > 8

  strBN.fill(0)

  for (let i = 0; i < starN; i++) {
    starPZ[i] = starZ[i]
    starZ[i] -= dz

    const sprite = starSprites[i]

    if (starZ[i] <= Z_MIN) {
      respawnStar(i, cx, cy)
      sprite.visible = false
      continue
    }

    // ── Perspective projection (inlined) ────────────────────────────────────
    //   screenX = x / z * FOCAL + centreX
    //   screenY = y / z * FOCAL + centreY
    const scale = FOCAL / starZ[i]
    const sx    = starX[i] * scale + cx
    const sy    = starY[i] * scale + cy

    if (sx < 0 || sx > w || sy < 0 || sy > h) {
      respawnStar(i, cx, cy)
      sprite.visible = false
      continue
    }

    // depth: 0 = far/dim/tiny, 1 = near/bright/large
    const depth = 1 - starZ[i] / Z_MAX

    // ── Update sprite ────────────────────────────────────────────────────────
    // The texture is 32×32; anchor is at (0.5, 0.5).
    // We scale so the visible glow radius ≈ depth * 10 px (close = 10 px halo).
    //   spriteScale = desiredRadius / textureHalfSize = (depth * 10) / 16
    sprite.visible = true
    sprite.x       = sx
    sprite.y       = sy
    sprite.scale.set(Math.max(0.02, depth * 0.625))
    sprite.alpha   = 0.07 + depth * 0.93

    // ── Streak bucket classification ─────────────────────────────────────────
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

  // ── Streak rendering — 4 stroke() calls → 4 WebGL draw calls ────────────
  //
  // Each bucket emits all its line segments into a single Graphics path,
  // then stroke() finalises and submits it.  Calling stroke() on PixiJS v8
  // Graphics commits the current accumulated path, so buckets don't bleed
  // into each other.
  streakGfx.clear()
  if (doStreaks) {
    for (let b = 0; b < STREAK_BUCKETS; b++) {
      const n = strBN[b]
      if (n === 0) continue
      const px = strPX[b], py = strPY[b]
      const cx2 = strCX[b], cy2 = strCY[b]
      for (let j = 0; j < n; j++) {
        streakGfx.moveTo(px[j],  py[j])
        streakGfx.lineTo(cx2[j], cy2[j])
      }
      streakGfx.stroke({ color: 0xc8dcff, alpha: STREAK_ALPHAS[b], width: STREAK_WIDTHS[b] })
    }
  }
}

// ─── Lifecycle ────────────────────────────────────────────────────────────────

const ro = new ResizeObserver(resize)

onMounted(async () => {
  const el  = containerRef.value
  const w   = el.clientWidth
  const h   = el.clientHeight
  const dpr = Math.min(window.devicePixelRatio || 1, 1.5)

  // ── Initialise PixiJS Application ─────────────────────────────────────────
  app = new Application()
  await app.init({
    width:           w,
    height:          h,
    backgroundColor: 0x05060f,
    backgroundAlpha: 1,
    antialias:       false,   // background effect doesn't need AA
    resolution:      dpr,
    autoDensity:     true,    // scales the canvas CSS size to match logical px
  })

  // Attach the PixiJS-managed <canvas> to our host element
  Object.assign(app.canvas.style, {
    position: 'absolute',
    inset:    '0',
    width:    '100%',
    height:   '100%',
  })
  el.appendChild(app.canvas)

  // ── Build scene graph ──────────────────────────────────────────────────────
  // Streaks drawn first (behind stars)
  streakGfx = new Graphics()
  app.stage.addChild(streakGfx)

  // All star sprites share the same texture → PixiJS merges into 1 draw call
  starTex = createStarTexture()
  const starContainer = new Container()
  app.stage.addChild(starContainer)

  starN = props.starCount
  allocBuffers(starN)
  initStars(w / 2, h / 2)

  starSprites = []
  for (let i = 0; i < starN; i++) {
    const s = new Sprite(starTex)
    s.anchor.set(0.5)
    s.visible = false
    starContainer.addChild(s)
    starSprites.push(s)
  }

  // ── Start animation ────────────────────────────────────────────────────────
  app.ticker.add(tick)
  ro.observe(el)
})

onUnmounted(() => {
  ro.disconnect()
  if (app) {
    app.ticker.remove(tick)
    // Destroy the app, its renderer, and all GPU resources
    app.destroy(true, { children: true, texture: false })
    app = null
  }
  starTex?.destroy()
  starTex     = null
  starSprites = []
  streakGfx   = null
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

