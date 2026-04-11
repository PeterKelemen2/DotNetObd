<script setup>
import BaseGauge from './BaseGauge.vue'

const props = defineProps({
  value:            { type: Number, required: true },
  min:              { type: Number, default: 0 },
  max:              { type: Number, default: 7 },
  multiplier:       { type: Number, default: 1000 },
  needleColor:      { type: String,  default: '#ff3b3b' },
  showBorder:       { type: Boolean, default: false },
  redlineThreshold: { type: Number, default: 6 },
  size:             { type: Number, default: 320 },
})
</script>

<template>
  <BaseGauge
      v-bind="props"
      unit="×1000 RPM"
      label="RPM Gauge"
  />
</template>

