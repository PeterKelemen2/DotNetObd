<script setup>
import { computed } from 'vue'
import { useSpotifyNavigator } from '@/composables/useSpotifyNavigator'
import { Disc, Play, Pause, SkipForward, SkipBack, Shuffle, Repeat, Repeat1 } from 'lucide-vue-next'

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
  <div class="relative w-[350px] flex flex-col gap-2 rounded-xl overflow-hidden p-3">

    <!-- Background image -->
    <div class="absolute inset-0 z-1">
      <img
        v-if="playbackImageUrl"
        :src="playbackImageUrl"
        alt=""
        class="h-full w-full object-cover scale-110"
        style="filter: blur(4px) saturate(100%)"
      />
      <div v-else class="h-full w-full bg-gray-700" />
      <div class="absolute inset-0 bg-black/50" />
    </div>

    <div class="flex items-center gap-3 z-2">

      <!-- Album art -->
      <div class="shrink-0 size-16 rounded-lg overflow-hidden bg-gray-800 shadow-lg shadow-black/70">
        <img
          v-if="playbackImageUrl"
          :src="playbackImageUrl"
          alt="Album cover"
          class="h-full w-full object-cover [shadow:0_1px_4px_rgba(0,0,0,0.8)]"
        />
        <div v-else class="h-full w-full grid place-items-center text-gray-400">
          <Disc class="size-10" />
        </div>
      </div>

      <!-- Track info -->
      <div class="flex-1 min-w-0 [text-shadow:0_1px_4px_rgba(0,0,0,0.8)]">
        <p class=" text-sm font-semibold text-white truncate">{{ spotify.playback.value.songName ?? spotify.selectedTrackItem.value?.songName ?? 'No track' }}</p>
        <p class="text-xs text-gray-300 truncate">{{ (spotify.playback.value.artistNames?.length ? spotify.playback.value.artistNames.join(', ') : spotify.selectedTrackItem.value?.artistNames?.join(', ')) ?? 'Unknown artist' }}</p>
        <p class="text-xs text-gray-400 truncate">{{ spotify.playback.value.albumName ?? spotify.selectedTrackItem.value?.albumName ?? 'Unknown album' }}</p>
      </div>

      <!-- Controls -->
      <div class="flex items-center gap-2 shrink-0 [&>*]:[filter:drop-shadow(0_1px_4px_rgba(0,0,0,0.8))]">
        <Shuffle class="size-4" :class="spotify.shuffleEnabled.value ? 'text-white' : 'text-gray-500'" />
<!--        <SkipBack class="size-4 text-white" />-->
        <Pause v-if="spotify.playback.value.isPlaying" class="size-5 text-white" />
        <Play v-else class="size-5 text-white" />
<!--        <SkipForward class="size-4 text-white" />-->
        <Repeat1 v-if="spotify.shuffleEnabled.value === 'track'" class="size-4 text-white" />
        <Repeat v-else class="size-4" :class="spotify.shuffleEnabled.value === 'context' ? 'text-white' : 'text-gray-500'" />
      </div>

    </div>

    <!-- Progress bar -->
    <div
      class="h-1.5 rounded-full bg-gray-800 shadow shadow-black/70 overflow-hidden z-2"
      role="progressbar"
      :aria-valuenow="Math.round(progressPercent)"
      aria-valuemin="0"
      aria-valuemax="100"
    >
      <div class="h-full bg-gray-400 transition-all duration-300" :style="{ width: `${progressPercent}%` }" />
    </div>
  </div>
</template>

