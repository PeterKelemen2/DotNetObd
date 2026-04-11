import { computed } from 'vue'
import { ARC_START_DEG, ARC_END_DEG, ARC_SWEEP_DEG, buildArcPath } from './gaugeConstants.js'
import { formatByHint } from '@/utils/formatByHint'

/**
 * Handles all angle-mapping and arc-path computation for the gauge.
 *
 * @param {object} props - Component props (value, min, max, multiplier, redlineThreshold, formatHint)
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

  /** Format digital readout using shared backend-hint formatter. */
  const formattedValue = computed(() =>
    formatByHint(props.value, props.formatHint, { includePercentSymbol: false }))

  /** Whether the needle is currently in the redline zone */
  const isInRedline = computed(() => displayValue.value >= props.redlineThreshold)

  /** Current needle angle in SVG degrees */
  const needleAngleDeg = computed(() => valueToAngle(displayValue.value))

  /** Full background track arc (entire sweep) */
  const fullArcPath = computed(() => buildArcPath(ARC_START_DEG, ARC_END_DEG))

  /**
   * Active fill arc: ARC_START → needle.
   * Always tracks the needle exactly — the redline overlay is drawn on top of this.
   * Returns null when the needle is at the minimum position.
   */
  const normalArcPath = computed(() => {
    if (needleAngleDeg.value <= ARC_START_DEG) return null
    return buildArcPath(ARC_START_DEG, needleAngleDeg.value)
  })

  /**
   * Redline overlay arc: redlineThreshold → needle.
   * Drawn on top of normalArcPath to recolor the redline portion in red.
   * Returns null when needle is below the redline threshold.
   */
  const redlineArcPath = computed(() => {
    const redlineAngle = valueToAngle(props.redlineThreshold)
    if (needleAngleDeg.value <= redlineAngle) return null
    return buildArcPath(redlineAngle, needleAngleDeg.value)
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
