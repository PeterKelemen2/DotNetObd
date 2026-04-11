import { computed } from 'vue'
import {
  CX, CY,
  TICK_OUTER, TICK_INNER,
  MINOR_TICK_OUTER, MINOR_TICK_INNER,
  LABEL_DIST,
} from './gaugeConstants.js'

/**
 * Computes major and minor tick-mark geometry for the gauge face.
 *
 * @param {object}   props         - Component props (min, max, redlineThreshold, tickStep, minorTickCount)
 * @param {Function} valueToAngle  - Angle-mapping function from useGaugeMath
 */
export function useGaugeTicks(props, valueToAngle) {
  /** Major ticks at every tickStep from min → max */
  const ticks = computed(() => {
    const result   = []
    const tickStep = props.tickStep ?? 1
    for (let v = props.min; v <= props.max; v += tickStep) {
      const angle = valueToAngle(v)
      const rad   = (angle * Math.PI) / 180
      result.push({
        label: String(v),
        angle,
        outerX: CX + TICK_OUTER * Math.cos(rad),
        outerY: CY + TICK_OUTER * Math.sin(rad),
        innerX: CX + TICK_INNER * Math.cos(rad),
        innerY: CY + TICK_INNER * Math.sin(rad),
        labelX: CX + LABEL_DIST * Math.cos(rad),
        labelY: CY + LABEL_DIST * Math.sin(rad),
        isRedline: v >= props.redlineThreshold,
      })
    }
    return result
  })

  /**
   * Minor ticks: (minorTickCount - 1) evenly-spaced marks between each major tick.
   * e.g. minorTickCount=5 → 4 minor ticks per interval (at 20%, 40%, 60%, 80%).
   */
  const minorTicks = computed(() => {
    const result      = []
    const tickStep    = props.tickStep ?? 1
    const minorCount  = props.minorTickCount ?? 5
    for (let majorV = props.min; majorV < props.max; majorV += tickStep) {
      for (let j = 1; j < minorCount; j++) {
        const v = majorV + j * (tickStep / minorCount)
        if (v >= props.max) break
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

  return { ticks, minorTicks }
}

