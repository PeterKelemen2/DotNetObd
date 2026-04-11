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
 * @param {object}   props         - Component props (min, max, redlineThreshold)
 * @param {Function} valueToAngle  - Angle-mapping function from useGaugeMath
 */
export function useGaugeTicks(props, valueToAngle) {
  /** Major ticks at each integer step from min → max */
  const ticks = computed(() => {
    const result = []
    for (let v = props.min; v <= props.max; v++) {
      const angle  = valueToAngle(v)
      const rad    = (angle * Math.PI) / 180
      result.push({
        label:  String(v),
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

  /** Minor ticks: 5 subdivisions between each major tick */
  const minorTicks = computed(() => {
    const result     = []
    const steps      = props.max - props.min
    const minorCount = 5
    for (let i = 0; i < steps; i++) {
      for (let j = 1; j < minorCount; j++) {
        const v   = props.min + i + j / minorCount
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

