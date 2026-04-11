import { computed } from 'vue'
import { CX, CY, NEEDLE_LENGTH, NEEDLE_TIP_WIDTH, NEEDLE_WIDTH, NEEDLE_TAIL } from './gaugeConstants.js'

// Radius of the circle placed at the needle tip to soften the sharp point.
const TIP_RADIUS = 0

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
   * Needle body: trapezoid with a narrow flat tip and a wider base.
   *   tip-right → base-right → base-left → tip-left  (clockwise)
   * All positions are absolute SVG coordinates; rotation is handled by the
   * parent <g> transform, pivoting around (CX, CY).
   */
  const needlePoints = computed(() => {
    const tipRight  = `${CX + NEEDLE_TIP_WIDTH},${CY + NEEDLE_LENGTH}`
    const baseRight = `${CX + NEEDLE_WIDTH},${CY - NEEDLE_TAIL}`
    const baseLeft  = `${CX - NEEDLE_WIDTH},${CY - NEEDLE_TAIL}`
    const tipLeft   = `${CX - NEEDLE_TIP_WIDTH},${CY + NEEDLE_LENGTH}`
    return `${tipRight} ${baseRight} ${baseLeft} ${tipLeft}`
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

  /**
   * Small circle placed on top of the needle tip to give it a slightly
   * rounded appearance. Position is constant (pure function of constants).
   */
  const needleTip = { cx: CX, cy: CY + NEEDLE_LENGTH, r: TIP_RADIUS }

  return { needlePoints, needleBasePoints, needleShadowColor, needleTip }
}
