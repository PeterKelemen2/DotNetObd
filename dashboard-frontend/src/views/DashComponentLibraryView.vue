<script setup>
import { ref } from 'vue'
import RpmGauge from "@/components/dashboard/RpmGauge.vue";
import BaseGauge from "@/components/dashboard/BaseGauge.vue";
import SpeedGauge from "@/components/dashboard/SpeedGauge.vue";
import CoolantGauge from "@/components/dashboard/CoolantGauge.vue";
import ThrottleBarGauge from "@/components/dashboard/ThrottleBarGauge.vue";

const gaugeSize = 270
const interactiveRpm = ref(2000)
const interactiveSpeed = ref(30)
const interactiveCoolant = ref(30)
const interactiveThrottle = ref(30)
</script>

<template>
  <div class="library-page">
    <h1>Component Library</h1>

    <section class="component-section">
      <h2>RPM Gauge</h2>
      <div class="component-row">
        <div class="component-demo">
          <h3>Default (0 RPM)</h3>
          <RpmGauge :value="0" :size="gaugeSize" />
        </div>
        <div class="component-demo">
          <h3>Mid Range (3500 RPM)</h3>
          <RpmGauge :value="3500" :size="gaugeSize" />
        </div>
        <div class="component-demo">
          <h3>Redline (6500 RPM)</h3>
          <RpmGauge :value="6500" :size="gaugeSize"/>
        </div>
        <div class="component-demo">
          <h3>Interactive</h3>
          <RpmGauge :value="interactiveRpm" :size="gaugeSize" :show-border="true" />
          <input
            type="range"
            min="0"
            max="7000"
            step="20"
            v-model.number="interactiveRpm"
            class="rpm-slider"
          />
          <span class="rpm-label">{{ interactiveRpm.toLocaleString() }} RPM</span>
        </div>
      </div>
    </section>

    <section class="component-section">
      <h2>Speed Gauge</h2>
      <div class="component-row">
        <div class="component-demo">
          <h3>Default (0 km/h)</h3>
          <SpeedGauge :value="0" :size="gaugeSize" />
        </div>
        <div class="component-demo">
          <h3>Mid Range (50 km/h)</h3>
          <SpeedGauge :value="50" :size="gaugeSize" />
        </div>
        <div class="component-demo">
          <h3>Redline (120 km/h)</h3>
          <SpeedGauge :value="120" :size="gaugeSize"/>
        </div>
        <div class="component-demo">
          <h3>Interactive</h3>
          <SpeedGauge :value="interactiveSpeed" :size="gaugeSize" :show-border="true" />
          <input
              type="range"
              min="0"
              max="220"
              step="5"
              v-model.number="interactiveSpeed"
              class="rpm-slider"
          />
          <span class="rpm-label">{{ interactiveSpeed.toLocaleString() }} km/h</span>
        </div>
      </div>
    </section>

    <section class="component-section">
      <h2>Coolant Gauge</h2>
      <div class="component-row">
        <div class="component-demo">
          <h3>Default (0 °C)</h3>
          <CoolantGauge :value="0" :size="gaugeSize" />
        </div>
        <div class="component-demo">
          <h3>Cool (40 °C)</h3>
          <CoolantGauge :value="40" :size="gaugeSize" />
        </div>
        <div class="component-demo">
          <h3>Operational (90 °C)</h3>
          <CoolantGauge :value="90" :size="gaugeSize"/>
        </div>
        <div class="component-demo">
          <h3>Interactive</h3>
          <CoolantGauge :value="interactiveCoolant" :size="gaugeSize" :show-border="true" />
          <input
              type="range"
              min="0"
              max="220"
              step="5"
              v-model.number="interactiveCoolant"
              class="rpm-slider"
          />
          <span class="rpm-label">{{ interactiveCoolant.toLocaleString() }} °C</span>
        </div>
      </div>
    </section>

    <section class="component-section">
      <h2>Throttle Bar Gauge</h2>
      <div class="component-row">
        <div class="component-demo">
          <h3>Default (0 °C)</h3>
          <ThrottleBarGauge :value="0" :size="gaugeSize" />
        </div>
        <div class="component-demo">
          <h3>Cool (40 °C)</h3>
          <ThrottleBarGauge :value="40" :size="gaugeSize" />
        </div>
        <div class="component-demo">
          <h3>Operational (90 °C)</h3>
          <ThrottleBarGauge :value="90" :size="gaugeSize"/>
        </div>
        <div class="component-demo">
          <h3>Interactive</h3>
          <ThrottleBarGauge :value="interactiveThrottle"  :show-border="true" />
          <input
              type="range"
              min="0"
              max="100"
              step="2"
              v-model.number="interactiveThrottle"
              class="rpm-slider"
          />
          <span class="rpm-label">{{ interactiveThrottle.toLocaleString() }} %</span>
        </div>
      </div>
    </section>
  </div>
</template>

<style scoped>
.library-page {
  padding: 2rem;
  color: #e2e8f0;
  background: #0f172a;
  min-height: 100vh;
}

h1 {
  font-size: 2rem;
  margin-bottom: 2rem;
  color: #f8fafc;
}

.component-section {
  margin-bottom: 3rem;
}

.component-section h2 {
  font-size: 1.25rem;
  color: #94a3b8;
  border-bottom: 1px solid #1e293b;
  padding-bottom: 0.5rem;
  margin-bottom: 1.5rem;
}

.component-row {
  display: flex;
  flex-wrap: wrap;
  gap: 2rem;
  align-items: flex-start;
}

.component-demo {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 0.75rem;
}

.component-demo h3 {
  font-size: 0.85rem;
  color: #64748b;
  text-align: center;
}

.rpm-slider {
  width: 200px;
  accent-color: #ef4444;
}

.rpm-label {
  font-size: 0.85rem;
  color: #94a3b8;
  font-variant-numeric: tabular-nums;
}
</style>