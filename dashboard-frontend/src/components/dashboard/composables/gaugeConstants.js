// ─── SVG Layout Constants ─────────────────────────────────────────────────────

export const SVG_SIZE = 300
export const CX = SVG_SIZE / 2   // 150
export const CY = SVG_SIZE / 2   // 150

// Arc geometry
// Start: 135° (7–8 o'clock), End: 405° — total sweep = 270°
// In SVG, 0° is at 3 o'clock, angles increase clockwise.
export const ARC_START_DEG  = 135
export const ARC_END_DEG    = 405
export const ARC_SWEEP_DEG  = ARC_END_DEG - ARC_START_DEG  // 270°

export const R                = 108   // arc radius
export const TRACK_WIDTH      = 10    // stroke width of arc track
export const LABEL_FONT_SIZE  = 11
export const HUB_RADIUS       = 10
export const TICK_OUTER       = R + 7    // tick outside arc
export const TICK_INNER       = R - 4    // tick inside arc
export const MINOR_TICK_OUTER = R + 4 
export const MINOR_TICK_INNER = R - 4
export const LABEL_DIST       = R + 22   // label distance from center
export const faceRadius       = R + TRACK_WIDTH / 2 + 30

// ─── Needle constants ─────────────────────────────────────────────────────────

export const NEEDLE_LENGTH    = R - TRACK_WIDTH / 2 + 12
export const NEEDLE_TIP_WIDTH = 1.5   // half-width at the tip (flat end)
export const NEEDLE_WIDTH     = 4     // half-width at the widest point (base)
export const NEEDLE_TAIL      = 18

// ─── Pure Math Helpers ────────────────────────────────────────────────────────

/**
 * Convert polar (angle in degrees) to Cartesian coordinates.
 */
export function polarToCartesian(cx, cy, r, angleDeg) {
  const rad = (angleDeg * Math.PI) / 180
  return {
    x: cx + r * Math.cos(rad),
    y: cy + r * Math.sin(rad),
  }
}

/**
 * Build an SVG arc path string between two angles.
 * @param {number} startDeg - Start angle in degrees
 * @param {number} endDeg   - End angle in degrees
 * @param {number} r        - Radius (defaults to arc radius R)
 * @returns {string} SVG path `d` attribute
 */
export function buildArcPath(startDeg, endDeg, r = R) {
  const start = polarToCartesian(CX, CY, r, startDeg)
  const end   = polarToCartesian(CX, CY, r, endDeg)
  const sweep = endDeg - startDeg
  const largeArc  = Math.abs(sweep) > 180 ? 1 : 0
  const sweepFlag = sweep >= 0 ? 1 : 0
  return `M ${start.x} ${start.y} A ${r} ${r} 0 ${largeArc} ${sweepFlag} ${end.x} ${end.y}`
}

