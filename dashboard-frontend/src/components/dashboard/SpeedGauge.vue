<script setup>
import BaseGauge from './BaseGauge.vue'

const props = defineProps({
  value:            { type: Number, required: true },
  min:              { type: Number, default: 0 },
  max:              { type: Number, default: 220 },
  multiplier:       { type: Number, default: 1 },
  needleColor:      { type: String,  default: '#ff3b3b' },
  showBorder:       { type: Boolean, default: false },
  redlineThreshold: { type: Number, default: 180 },
  size:             { type: Number, default: 320 },
  /** Major tick every 20 km/h → 0, 20, 40 … 220 (12 ticks) */
  tickStep:         { type: Number, default: 20 },
  /** 5 subdivisions → 4 minor ticks per interval (every 5 km/h) */
  minorTickCount:   { type: Number, default: 5 },
})
</script>

<template>
  <BaseGauge
      v-bind="props"
      unit="km/h"
      label="Speed Gauge"
  />
</template>

