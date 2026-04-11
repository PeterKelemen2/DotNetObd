<script setup>
import BaseGauge from './BaseGauge.vue'

const props = defineProps({
  value:            { type: Number, required: true },
  min:              { type: Number, default: 0 },
  max:              { type: Number, default: 180 },
  multiplier:       { type: Number, default: 1 },
  formatHint:       { type: String, default: 'Integer' },
  needleColor:      { type: String,  default: '#ff3b3b' },
  showBorder:       { type: Boolean, default: false },
  redlineThreshold: { type: Number, default: 105 },
  size:             { type: Number, default: 320 },
  tickStep:         { type: Number, default: 45 }, // Major tick every 20 km/h 
  minorTickCount:   { type: Number, default: 3 }, // val-1 minor ticks between each major one
  /** Values to highlight — plain numbers use needleColor; objects allow a custom color */
  highlightTicks:   { type: Array, default: () => [90] },
})
</script>

<template>
  <BaseGauge
      v-bind="props"
      unit="Coolant Temp °C"
      label="Coolant temp"
  />
</template>
