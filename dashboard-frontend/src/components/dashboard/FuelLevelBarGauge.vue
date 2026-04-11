<script setup>
import BaseBarGauge from "@/components/dashboard/BaseBarGauge.vue";

const props = defineProps({
  value:            { type: Number, required: true },
  min:              { type: Number, default: 0 },
  max:              { type: Number, default: 100 },
  multiplier:       { type: Number, default: 1 },
  needleColor:      { type: String,  default: '#ff3b3b' },
  showBorder:       { type: Boolean, default: false },
  // Fuel warning below 20%.
  redlineThreshold: { type: Number, default: 20 },
  redlineDirection: { type: String, default: 'low' },
  width:            { type: Number, default: 300 },
  height:           { type: Number, default: 80 },
  label:            { type: String,  default: 'Fuel Level' },
  tickStep:         { type: Number, default: 50 },
  minorTickCount:   { type: Number, default: 2 },
  showValue:        { type: Boolean, default: false },
  showTicks:        { type: Boolean, default: true },
  showLabels:       { type: Boolean, default: true },
})
</script>

<template>
  <BaseBarGauge
      v-bind="props"
      unit="Fuel Level %"
      label="Fuel Level"
  />
</template>

<style scoped>

</style>