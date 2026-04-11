<script setup>
import { ref, computed, onMounted, onUnmounted } from 'vue'
import { getSettings, saveSettings, getStatus } from '@/services/apiService'

const KNOWN_BAUD_RATES = [9600, 38400, 57600, 115200]
const PORT_SUGGESTIONS = [
  '/dev/rfcomm0', '/dev/rfcomm1', '/dev/ttyUSB0', '/dev/ttyUSB1',
  '/dev/ttyUSB2', '/dev/ttyS0', '/dev/ttyS1', 'COM1', 'COM2', 'COM3', 'COM4', 'COM5'
]

const serialPort = ref('')
const baudRate = ref(38400)
const baudSelectValue = ref('38400')
const customBaud = ref('')

const connectionStatus = ref(null)
const lastConnectedAt = ref(null)
const polling = ref(false)

const saved = ref(false)
const error = ref('')
const saving = ref(false)

const isKnownBaud = computed(() => KNOWN_BAUD_RATES.includes(baudRate.value))
const showCustomBaud = computed(() => baudSelectValue.value === 'custom')
const showBaudWarning = computed(() => !isKnownBaud.value && baudRate.value > 0)

const statusClasses = computed(() => ({
  'Connected':    'bg-green-500 text-white',
  'Connecting':   'bg-yellow-400 text-black',
  'Reconnecting': 'bg-red-500 text-white',
}[connectionStatus.value] ?? 'bg-gray-400 text-white'))

function onBaudSelectChange() {
  if (baudSelectValue.value !== 'custom') {
    baudRate.value = parseInt(baudSelectValue.value)
    customBaud.value = ''
  } else {
    baudRate.value = 0
  }
}

function onCustomBaudInput() {
  const val = parseInt(customBaud.value)
  baudRate.value = isNaN(val) ? 0 : val
}

async function loadSettings() {
  try {
    const data = await getSettings()
    serialPort.value = data.serialPort
    baudRate.value = data.baudRate
    if (KNOWN_BAUD_RATES.includes(data.baudRate)) {
      baudSelectValue.value = data.baudRate.toString()
    } else {
      baudSelectValue.value = 'custom'
      customBaud.value = data.baudRate.toString()
    }
  } catch {
    error.value = 'Failed to load settings.'
  }
}

async function pollStatus() {
  polling.value = true
  try {
    const data = await getStatus()
    connectionStatus.value = data.connectionStatus
    lastConnectedAt.value = data.lastConnectedAt
      ? new Date(data.lastConnectedAt).toUTCString()
      : 'Never'
  } catch { /* keep last values */ }
  finally { polling.value = false }
}

async function onSubmit() {
  error.value = ''
  saved.value = false

  if (!serialPort.value.trim()) { error.value = 'Serial port must not be empty.'; return }
  if (baudRate.value <= 0) { error.value = 'Baud rate must be a positive number.'; return }

  saving.value = true
  try {
    await saveSettings(serialPort.value.trim(), baudRate.value)
    saved.value = true
  } catch (e) {
    error.value = e.response?.data?.error ?? 'Failed to save settings.'
  } finally {
    saving.value = false
  }
}

let interval
onMounted(async () => {
  await loadSettings()
  await pollStatus()
  interval = setInterval(pollStatus, 2000)
})
onUnmounted(() => clearInterval(interval))
</script>

<template>
  <div class="max-w-2xl mx-auto p-6 space-y-6">
    <h1 class="text-2xl font-bold">Settings</h1>

    <!-- Success banner -->
    <div v-if="saved" class="flex items-center justify-between bg-green-100 text-green-800 border border-green-300 rounded p-3 text-sm">
      <span>✅ Settings saved. Reconnecting to adapter…</span>
      <button @click="saved = false" class="text-green-600 hover:text-green-900 font-bold ml-4">✕</button>
    </div>

    <!-- Error banner -->
    <div v-if="error" class="flex items-center justify-between bg-red-100 text-red-800 border border-red-300 rounded p-3 text-sm">
      <span>⚠️ {{ error }}</span>
      <button @click="error = ''" class="text-red-600 hover:text-red-900 font-bold ml-4">✕</button>
    </div>

    <!-- Connection status card -->
    <div class="border rounded-lg overflow-hidden shadow-sm">
      <div class="flex items-center justify-between bg-gray-50 px-4 py-3 border-b">
        <h2 class="font-semibold">Connection</h2>
        <span v-if="polling" class="text-xs text-gray-400">Polling…</span>
      </div>
      <div class="px-4 py-3 grid grid-cols-3 gap-y-2 text-sm">
        <span class="font-medium text-gray-600">Status</span>
        <span class="col-span-2">
          <span v-if="connectionStatus" :class="['text-xs font-semibold px-2 py-0.5 rounded-full', statusClasses]">
            {{ connectionStatus }}
          </span>
          <span v-else class="text-gray-400">—</span>
        </span>
        <span class="font-medium text-gray-600">Last Connected</span>
        <span class="col-span-2 text-gray-700">{{ lastConnectedAt ?? 'Never' }}</span>
      </div>
    </div>

    <!-- Adapter settings card -->
    <div class="border rounded-lg overflow-hidden shadow-sm">
      <div class="bg-gray-50 px-4 py-3 border-b">
        <h2 class="font-semibold">Adapter Settings</h2>
      </div>
      <form @submit.prevent="onSubmit" class="px-4 py-4 space-y-4">

        <!-- Serial Port -->
        <div>
          <label class="block text-sm font-medium text-gray-700 mb-1">Serial Port</label>
          <input
            v-model="serialPort"
            list="port-suggestions"
            placeholder="/dev/rfcomm1"
            class="w-full border border-gray-300 rounded px-3 py-2 text-sm font-mono focus:outline-none focus:ring-2 focus:ring-blue-500"
          />
          <datalist id="port-suggestions">
            <option v-for="p in PORT_SUGGESTIONS" :key="p" :value="p" />
          </datalist>
        </div>

        <!-- Baud Rate -->
        <div>
          <label class="block text-sm font-medium text-gray-700 mb-1">Baud Rate</label>
          <select
            v-model="baudSelectValue"
            @change="onBaudSelectChange"
            class="w-full border rounded px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500"
          >
            <option v-for="b in KNOWN_BAUD_RATES" :key="b" :value="b.toString()">{{ b }}</option>
            <option value="custom">Other…</option>
          </select>

          <input
            v-if="showCustomBaud"
            v-model="customBaud"
            @input="onCustomBaudInput"
            type="number"
            min="1"
            placeholder="Enter baud rate"
            class="mt-2 w-full border rounded px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-blue-500"
          />

          <p v-if="showBaudWarning" class="mt-1 text-xs text-yellow-600">
            ⚠️ Non-standard baud rate — the adapter may not support this value.
          </p>
        </div>

        <button
          type="submit"
          :disabled="saving"
          class="bg-blue-600 hover:bg-blue-700 disabled:opacity-50 text-white text-sm font-medium px-4 py-2 rounded transition-colors"
        >
          {{ saving ? 'Saving…' : 'Save & Reconnect' }}
        </button>
      </form>
    </div>
  </div>
</template>

