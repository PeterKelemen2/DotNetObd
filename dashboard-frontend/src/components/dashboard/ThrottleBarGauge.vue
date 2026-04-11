<script setup>
import BaseBarGauge from "@/components/dashboard/BaseBarGauge.vue";

const props = defineProps({
  value:            { type: Number, required: true },
  min:              { type: Number, default: 0 },
  max:              { type: Number, default: 100 },
  multiplier:       { type: Number, default: 1 },
  needleColor:      { type: String,  default: '#ff3b3b' },
  showBorder:       { type: Boolean, default: false },
  redlineThreshold: { type: Number, default: 80 },
  width:            { type: Number, default: 300 },
  height:           { type: Number, default: 80 },
  label:            { type: String,  default: 'Throttle' },
  tickStep:         { type: Number, default: 50 },
  minorTickCount:   { type: Number, default: 2 },
  showValue:        { type: Boolean, default: true },
  showTicks:        { type: Boolean, default: true },
  showLabels:       { type: Boolean, default: true },
})
</script>

<template>
  <BaseBarGauge
      v-bind="props"
      unit="Throttle %"
      label="Throttle Bar Gauge"
  />
</template>

<style scoped>

</style>