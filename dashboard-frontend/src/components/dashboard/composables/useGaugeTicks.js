import { computed } from 'vue'
import {
  CX, CY,
  TICK_OUTER, TICK_INNER,
  MINOR_TICK_OUTER, MINOR_TICK_INNER,
  LABEL_DIST,
} from './gaugeConstants.js'

/**
 * Build a value → color lookup map from the highlightTicks prop.
 * Each entry can be a plain number (uses defaultColor) or { value, color? }.
 * Values are rounded to 8 decimal places to absorb floating-point drift.
 *
 * @param {Array}  items        - highlightTicks prop value
 * @param {string} defaultColor - fallback color (e.g. needleColor)
 * @returns {Map<number, string>}
 */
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

/** Round a computed tick value to 8 decimal places for map lookup. */
const snap = v => Math.round(v * 1e8) / 1e8

/**
 * Computes major and minor tick-mark geometry for the gauge face.
 *
 * @param {object}   props         - Component props
 *   (min, max, redlineThreshold, tickStep, minorTickCount, highlightTicks, needleColor)
 * @param {Function} valueToAngle  - Angle-mapping function from useGaugeMath
 */
export function useGaugeTicks(props, valueToAngle) {
  /** Major ticks at every tickStep from min → max */
  const ticks = computed(() => {
    const result       = []
    const tickStep     = props.tickStep ?? 1
    const highlightMap = buildHighlightMap(props.highlightTicks, props.needleColor)
    for (let v = props.min; v <= props.max; v += tickStep) {
      const angle        = valueToAngle(v)
      const rad          = (angle * Math.PI) / 180
      const highlightColor = highlightMap.get(snap(v)) ?? null
      result.push({
        label: String(v),
        angle,
        outerX: CX + TICK_OUTER * Math.cos(rad),
        outerY: CY + TICK_OUTER * Math.sin(rad),
        innerX: CX + TICK_INNER * Math.cos(rad),
        innerY: CY + TICK_INNER * Math.sin(rad),
        labelX: CX + LABEL_DIST * Math.cos(rad),
        labelY: CY + LABEL_DIST * Math.sin(rad),
        isRedline:     v >= props.redlineThreshold,
        isHighlighted: highlightColor !== null,
        highlightColor,
      })
    }
    return result
  })

  /**
   * Minor ticks: (minorTickCount - 1) evenly-spaced marks between each major tick.
   * e.g. minorTickCount=5 → 4 minor ticks per interval (at 20%, 40%, 60%, 80%).
   */
  const minorTicks = computed(() => {
    const result       = []
    const tickStep     = props.tickStep ?? 1
    const minorCount   = props.minorTickCount ?? 5
    const highlightMap = buildHighlightMap(props.highlightTicks, props.needleColor)
    for (let majorV = props.min; majorV < props.max; majorV += tickStep) {
      for (let j = 1; j < minorCount; j++) {
        const v = majorV + j * (tickStep / minorCount)
        if (v >= props.max) break
        const angle          = valueToAngle(v)
        const rad            = (angle * Math.PI) / 180
        const highlightColor = highlightMap.get(snap(v)) ?? null
        const outerR = highlightColor !== null ? TICK_OUTER : MINOR_TICK_OUTER
        const innerR = highlightColor !== null ? TICK_INNER : MINOR_TICK_INNER
        result.push({
          angle,
          outerX: CX + outerR * Math.cos(rad),
          outerY: CY + outerR * Math.sin(rad),
          innerX: CX + innerR * Math.cos(rad),
          innerY: CY + innerR * Math.sin(rad),
          isHighlighted: highlightColor !== null,
          highlightColor,
        })
      }
    }
    return result
  })

  return { ticks, minorTicks }
}



