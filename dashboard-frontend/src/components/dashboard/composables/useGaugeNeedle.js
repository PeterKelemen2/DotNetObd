import { computed } from 'vue'
import { CX, CY, NEEDLE_LENGTH, NEEDLE_WIDTH, NEEDLE_TAIL } from './gaugeConstants.js'

/**
 * Computes needle polygon geometry and drop-shadow color.
 *
 * The needle is drawn pointing DOWNWARD (+Y) in its local coordinate space.
 * The parent <g> applies a CSS rotation to point it at the correct angle,
 * with transform-origin at (CX, CY).
 *
 * @param {object} props - Component props (needleColor)
 */
export function useGaugeNeedle(props) {
  /**
   * Needle body: triangle with tip pointing down (+Y) and base above center (-Y).
   * All positions are absolute SVG coordinates; rotation is handled by the
   * parent <g> transform, pivoting around (CX, CY).
   */
  const needlePoints = computed(() => {
    const tip   = `${CX},${CY + NEEDLE_LENGTH}`
    const right = `${CX + NEEDLE_WIDTH},${CY - NEEDLE_TAIL}`
    const left  = `${CX - NEEDLE_WIDTH},${CY - NEEDLE_TAIL}`
    return `${tip} ${right} ${left}`
  })

  /** Base accent triangle — set r=0 to hide, increase to show a decorative base cap */
  const needleBasePoints = computed(() => {
    const r = 0
    return `${CX},${CY + NEEDLE_TAIL + 4} ${CX - r},${CY + r} ${CX + r},${CY + r}`
  })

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

  return { needlePoints, needleBasePoints, needleShadowColor }
}

