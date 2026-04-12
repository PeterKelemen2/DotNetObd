<script setup>
import { onMounted, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import { useSpotifyNavigator } from '@/composables/useSpotifyNavigator'

const route = useRoute()
const spotify = useSpotifyNavigator()
const itemRefs = ref([])

watch(
  () => spotify.trackIndex.value,
  (idx) => itemRefs.value[idx]?.scrollIntoView({ behavior: 'smooth', block: 'nearest' })
)

async function syncFromRoute() {
  const playlistId = String(route.params.id ?? '')
  if (!playlistId) return

  if (spotify.playlists.value.length === 0)
    await spotify.loadPlaylists()

  spotify.setSelectedPlaylistById(playlistId)
  const preferredTrackIndex = spotify.trackIndex.value
  await spotify.loadTracksForPlaylist(playlistId, preferredTrackIndex)
}

watch(() => route.params.id, () => {
  void syncFromRoute()
})

onMounted(() => {
  void syncFromRoute()
})
</script>

<template>
  <section class="flex h-[calc(100vh-13rem)] min-h-0 flex-col items-center gap-y-2 p-3">
    <div v-if="spotify.tracks.value.length === 0" class="text-sm text-gray-400">No tracks found in this playlist.</div>
    <div class="w-[350px] min-h-0 flex-1 overflow-y-auto px-5 py-5">
      <ul class="space-y-2">
        <li
          v-for="(track, idx) in spotify.tracks.value"
          :key="`${track.id}-${idx}`"
          :ref="el => itemRefs[idx] = el"
          :class="[
            'relative rounded-xl h-24 glass-inner-shadow',
            idx === spotify.trackIndex.value ? 'glass-selected' : 'glass-unselected',
          ]"
        >
          <div class="absolute inset-0 overflow-hidden rounded-xl">
            <div class="absolute inset-0">
              <img
                v-if="track.imageUrl"
                :src="track.imageUrl"
                alt="Album cover"
                class="h-full w-full object-cover"
                :class="idx === spotify.trackIndex.value ? 'opacity-100' : 'opacity-70'"
              />
              <div v-else class="h-full w-full bg-gray-800" />
            </div>
            <div class="absolute inset-0 z-10 bg-linear-to-t from-black/80 via-black/35 to-black/15" />
            <div class="relative z-20 h-full flex flex-col justify-end p-3">
              <div class="font-medium font-inter text-white">{{ track.songName }}</div>
              <div class="text-xs text-gray-200">{{ track.artistNames.join(', ') }} — {{ track.albumName }}</div>
            </div>
          </div>
        </li>
      </ul>
    </div>
  </section>
</template>

<style scoped>
.glass-inner-shadow {
  scroll-margin: 0.5rem;
  backdrop-filter: blur(6px) saturate(120%);
  -webkit-backdrop-filter: blur(6px) saturate(120%);
  box-shadow: 0 4px 16px rgba(0, 0, 0, 0.41);
}

.glass-inner-shadow::after {
  content: '';
  position: absolute;
  inset: 0;
  pointer-events: none;
  border-radius: inherit;
  z-index: 15;
  box-shadow:
    inset 10px 10px 16px rgba(172, 172, 172, 0.42),
    inset 0 -14px 24px rgba(34, 34, 34, 0.63);
  transition: opacity 0.2s ease;
}

.glass-selected {
  filter: saturate(120%);
}

.glass-unselected {
  filter: saturate(50%);
}

.glass-selected::after {
  opacity: 1;
}

.glass-unselected::after {
  opacity: 0.45;
}
</style>
