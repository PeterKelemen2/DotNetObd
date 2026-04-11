import { computed } from 'vue'
import { CX, CY, NEEDLE_LENGTH, NEEDLE_TIP_WIDTH, NEEDLE_WIDTH, NEEDLE_TAIL } from './gaugeConstants.js'

const CORNER_RADIUS = 3   // SVG units; auto-clamped per corner so it never overshoots

/**
 * Build an SVG path string for a convex polygon with rounded corners.
 * At each vertex the sharp corner is replaced with a small circular arc.
 *
 * Algorithm per vertex:
 *  1. Move `r` units back along the incoming edge  → tangent point t1
 *  2. Move `r` units forward along the outgoing edge → tangent point t2
 *  3. Draw a radius-r arc from t1 to t2
 *  4. The sweep flag is derived from the cross-product of the two edge
 *     directions (positive cross → clockwise arc, negative → CCW).
 *
 * @param {{ x: number, y: number }[]} pts
 * @param {number} r - desired corner radius (clamped to half the shorter adjacent edge)
 * @returns {string} SVG `d` attribute
 */
function roundedPolygonPath(pts, r) {
  const n     = pts.length
  const parts = []

  for (let i = 0; i < n; i++) {
    const prev = pts[(i - 1 + n) % n]
    const curr = pts[i]
    const next = pts[(i + 1) % n]

    const dx1 = prev.x - curr.x,  dy1 = prev.y - curr.y
    const dx2 = next.x - curr.x,  dy2 = next.y - curr.y
    const len1 = Math.hypot(dx1, dy1)
    const len2 = Math.hypot(dx2, dy2)

    const cr = Math.min(r, len1 / 2, len2 / 2)

    const t1 = { x: curr.x + (dx1 / len1) * cr, y: curr.y + (dy1 / len1) * cr }
    const t2 = { x: curr.x + (dx2 / len2) * cr, y: curr.y + (dy2 / len2) * cr }

    const cross = (dy1 / len1) * (dx2 / len2) - (dx1 / len1) * (dy2 / len2)
    const sweep = cross > 0 ? 1 : 0

    parts.push(i === 0 ? `M ${t1.x} ${t1.y}` : `L ${t1.x} ${t1.y}`)
    parts.push(`A ${cr} ${cr} 0 0 ${sweep} ${t2.x} ${t2.y}`)
  }

  parts.push('Z')
  return parts.join(' ')
}

/**
 * Computes needle path geometry and drop-shadow color.
 *
 * The needle is drawn pointing DOWNWARD (+Y) in its local coordinate space.
 * The parent <g> applies a CSS rotation to point it at the correct angle,
 * with transform-origin at (CX, CY).
 *
 * @param {object} props - Component props (needleColor)
 */
export function useGaugeNeedle(props) {
  /**
   * Needle body: trapezoid with rounded corners rendered as an SVG path.
   * tipRight → baseRight → baseLeft → tipLeft (counterclockwise in screen space).
   * CORNER_RADIUS is auto-clamped at tip corners by the narrow tip width.
   */
  const needlePath = computed(() => roundedPolygonPath([
    { x: CX + NEEDLE_TIP_WIDTH, y: CY + NEEDLE_LENGTH },  // tipRight
    { x: CX + NEEDLE_WIDTH,     y: CY - NEEDLE_TAIL     },  // baseRight
    { x: CX - NEEDLE_WIDTH,     y: CY - NEEDLE_TAIL     },  // baseLeft
    { x: CX - NEEDLE_TIP_WIDTH, y: CY + NEEDLE_LENGTH },  // tipLeft
  ], CORNER_RADIUS))

  /**
   * Drop-shadow color derived from the needle color.
   * Darkens to ~40% brightness with slight transparency.
   */
  const needleShadowColor = computed(() => {
    const hex = props.needleColor.replace('#', '')
    const r   = parseInt(hex.substring(0, 2), 16)
    const g   = parseInt(hex.substring(2, 4), 16)
    const b   = parseInt(hex.substring(4, 6), 16)
    return `rgba(${Math.floor(r * 0.4)}, ${Math.floor(g * 0.4)}, ${Math.floor(b * 0.4)}, 0.8)`
  })

  return { needlePath, needleShadowColor }
}
