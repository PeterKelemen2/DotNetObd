import { computed } from 'vue'
import { ARC_START_DEG, ARC_END_DEG, ARC_SWEEP_DEG, buildArcPath } from './gaugeConstants.js'

/**
 * Handles all angle-mapping and arc-path computation for the gauge.
 *
 * @param {object} props - Component props (value, min, max, multiplier, redlineThreshold)
 * @returns {{
 *   valueToAngle: (val: number) => number,
 *   displayValue: import('vue').ComputedRef<number>,
 *   formattedValue: import('vue').ComputedRef<string>,
 *   isInRedline:  import('vue').ComputedRef<boolean>,
 *   needleAngleDeg: import('vue').ComputedRef<number>,
 *   fullArcPath:    import('vue').ComputedRef<string>,
 *   normalArcPath:  import('vue').ComputedRef<string|null>,
 *   redlineArcPath: import('vue').ComputedRef<string|null>,
 * }}
 */
export function useGaugeMath(props) {
  /**
   * Map a domain value to a SVG angle (degrees).
   * Strategy:
   *  1. Clamp value between min and max
   *  2. Normalize → [0, 1]
   *  3. Map to arc angle
   */
  function valueToAngle(val) {
    const clamped    = Math.min(Math.max(val, props.min), props.max)
    const normalized = (clamped - props.min) / (props.max - props.min)
    return ARC_START_DEG + normalized * ARC_SWEEP_DEG
  }

  /** Display value: raw input divided by multiplier (e.g. 3500 → 3.5) */
  const displayValue = computed(() => props.value / props.multiplier)

  /** Formatted raw value for the digital readout */
  const formattedValue = computed(() => props.value.toLocaleString())

  /** Whether the needle is currently in the redline zone */
  const isInRedline = computed(() => displayValue.value >= props.redlineThreshold)

  /** Current needle angle in SVG degrees */
  const needleAngleDeg = computed(() => valueToAngle(displayValue.value))

  /** Full background track arc (entire sweep) */
  const fullArcPath = computed(() => buildArcPath(ARC_START_DEG, ARC_END_DEG))

  /**
   * Normal zone arc: ARC_START → min(needle, redlineThreshold)
   * Returns null when needle is at zero.
   */
  const normalArcPath = computed(() => {
    const redlineAngle = valueToAngle(props.redlineThreshold)
    const normalEnd    = Math.min(needleAngleDeg.value, redlineAngle)
    if (normalEnd <= ARC_START_DEG) return null
    return buildArcPath(ARC_START_DEG, normalEnd)
  })

  /**
   * Redline zone arc: redlineThreshold → needle position.
   * Starts 0.3° before threshold so the round cap of the normal arc
   * doesn't leave a visible gap at the join.
   * Returns null when needle is below redline.
   */
  const redlineArcPath = computed(() => {
    const redlineAngle = valueToAngle(props.redlineThreshold)
    if (needleAngleDeg.value <= redlineAngle) return null
    return buildArcPath(redlineAngle - 0.3, needleAngleDeg.value)
  })

  return {
    valueToAngle,
    displayValue,
    formattedValue,
    isInRedline,
    needleAngleDeg,
    fullArcPath,
    normalArcPath,
    redlineArcPath,
  }
}

