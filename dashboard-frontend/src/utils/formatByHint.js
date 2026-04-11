export function formatByHint(value, formatHint, { includePercentSymbol = true } = {}) {
  if (value == null) return 'N/A'

  switch (formatHint) {
    case 'Integer':
      return Math.round(value).toString()
    case 'OneDecimal':
      return value.toFixed(1)
    case 'TwoDecimals':
      return value.toFixed(2)
    case 'Percent':
      return includePercentSymbol ? `${value.toFixed(1)}%` : value.toFixed(1)
    default:
      return value.toFixed(2)
  }
}

