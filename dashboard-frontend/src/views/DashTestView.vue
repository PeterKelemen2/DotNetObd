<script setup>
import {ref} from "vue";
import BaseGauge from "@/components/dashboard/BaseGauge.vue";
import RpmGauge from "@/components/dashboard/RpmGauge.vue";
import SpeedGauge from "@/components/dashboard/SpeedGauge.vue";
import ThrottleGauge from "@/components/dashboard/ThrottleGauge.vue";
import CoolantGauge from "@/components/dashboard/CoolantGauge.vue";

const gaugeSize = 500
const gaugeSizeSmall = 300
const interactiveRpm = ref(2000)
const interactiveSpeed = ref(30)
const interactiveCoolant = ref(30)
const interactiveThrottle = ref(30)
</script>

<template>
  <div class="flex items-center justify-center h-full">
    <div class="flex items-end gap-6">
      <CoolantGauge :value="interactiveCoolant" :size="gaugeSizeSmall" :show-border="true" />
      <RpmGauge :value="interactiveRpm" :size="gaugeSize" :show-border="true" />
      <SpeedGauge :value="interactiveSpeed" :size="gaugeSize" :show-border="true" />
      <ThrottleGauge :value="interactiveThrottle" :size="gaugeSizeSmall" :show-border="true" />
    </div>
  </div>
  
</template>

<style scoped>

</style>