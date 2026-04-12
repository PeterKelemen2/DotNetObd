<script setup>
import { computed } from 'vue'
import { useSpotifyNavigator } from '@/composables/useSpotifyNavigator'

const spotify = useSpotifyNavigator()
const playbackImageUrl = computed(() => spotify.playback.value.imageUrl ?? spotify.selectedTrackItem.value?.imageUrl ?? null)

const safeDurationMs = computed(() => Math.max(0, spotify.playback.value.durationMs ?? 0))
const safeProgressMs = computed(() => {
  const raw = Math.max(0, spotify.playback.value.progressMs ?? 0)
  const duration = safeDurationMs.value
  return duration > 0 ? Math.min(raw, duration) : raw
})
const progressPercent = computed(() => {
  const duration = safeDurationMs.value
  if (duration <= 0) return 0
  return Math.min(100, Math.max(0, (safeProgressMs.value / duration) * 100))
})
const progressLabel = computed(() => formatDuration(safeProgressMs.value))
const durationLabel = computed(() => formatDuration(safeDurationMs.value))

function formatDuration(ms) {
  if (!Number.isFinite(ms) || ms < 0) return '0:00'

  const totalSeconds = Math.floor(ms / 1000)
  const minutes = Math.floor(totalSeconds / 60)
  const seconds = totalSeconds % 60
  return `${minutes}:${String(seconds).padStart(2, '0')}`
}
</script>

<template>
  <section class="space-y-4">
    <h2 class="text-lg font-semibold">Now Playing</h2>
    <div class="grid grid-cols-1 md:grid-cols-[240px_1fr] gap-4">
      <div class="rounded border border-gray-700 bg-gray-900/40 p-3">
        <img
          v-if="playbackImageUrl"
          :src="playbackImageUrl"
          alt="Album cover"
          class="w-full aspect-square object-cover rounded"
        />
        <div v-else class="w-full aspect-square rounded bg-gray-800 grid place-items-center text-sm text-gray-400">
          No image
        </div>
      </div>

      <div class="rounded border border-gray-700 bg-gray-900/40 p-4 space-y-2">
        <div class="text-sm text-gray-400">Status: <span class="text-white">{{ spotify.playback.value.isPlaying ? 'Playing' : 'Paused' }}</span></div>
        <div class="text-xl font-semibold">{{ spotify.playback.value.songName ?? spotify.selectedTrackItem.value?.songName ?? 'No track' }}</div>
        <div class="text-sm text-gray-300">{{ (spotify.playback.value.artistNames?.length ? spotify.playback.value.artistNames.join(', ') : spotify.selectedTrackItem.value?.artistNames?.join(', ')) ?? 'Unknown artist' }}</div>
        <div class="text-sm text-gray-400">{{ spotify.playback.value.albumName ?? spotify.selectedTrackItem.value?.albumName ?? 'Unknown album' }}</div>

        <div class="pt-1 space-y-1">
          <div class="h-2 rounded bg-gray-800 overflow-hidden" role="progressbar" :aria-valuenow="Math.round(progressPercent)" aria-valuemin="0" aria-valuemax="100">
            <div class="h-full bg-green-500 transition-all duration-300" :style="{ width: `${progressPercent}%` }" />
          </div>
          <div class="flex justify-between text-xs text-gray-400">
            <span>{{ progressLabel }}</span>
            <span>{{ durationLabel }}</span>
          </div>
        </div>

        <div class="pt-2 text-sm text-gray-200">
          <div>Shuffle: <span class="font-semibold">{{ spotify.shuffleEnabled.value ? 'On' : 'Off' }}</span></div>
          <div>Repeat: <span class="font-semibold">{{ spotify.repeatState.value }}</span></div>
        </div>
      </div>
    </div>
  </section>
</template>

