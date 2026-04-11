<script setup>
import BaseGauge from './BaseGauge.vue'
import defaultOverlayImage from "@/assets/Ford_Focus_Mk_I_wordmark.svg";

const props = defineProps({
  value:            { type: Number, required: true },
  min:              { type: Number, default: 0 },
  max:              { type: Number, default: 7 },
  multiplier:       { type: Number, default: 1000 },
  formatHint:       { type: String, default: 'Integer' },
  needleColor:      { type: String,  default: '#ff3b3b' },
  showBorder:       { type: Boolean, default: false },
  redlineThreshold: { type: Number, default: 6 },
  size:             { type: Number, default: 320 },
  overlayFadeStart: { type: Number, default: 4 },
  overlayFadeEnd:   { type: Number, default: 6 },
})
</script>

<template>
  <BaseGauge
      v-bind="props"
      unit="×1000 RPM"
      label="RPM Gauge"
  />
</template>
