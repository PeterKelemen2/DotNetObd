<script setup>
import { onMounted, watch } from 'vue'
import { useRoute } from 'vue-router'
import { useSpotifyNavigator } from '@/composables/useSpotifyNavigator'

const route = useRoute()
const spotify = useSpotifyNavigator()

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
  <section class="space-y-2">
    <h2 class="text-lg font-semibold">Tracks - {{ spotify.selectedPlaylist.value?.name ?? route.params.id }}</h2>
    <div v-if="spotify.tracks.value.length === 0" class="text-sm text-gray-400">No tracks found in this playlist.</div>
    <ul class="space-y-1">
      <li
        v-for="(track, idx) in spotify.tracks.value"
        :key="`${track.id}-${idx}`"
        :class="[
          'rounded px-3 py-2 border',
          idx === spotify.trackIndex.value ? 'border-blue-400 bg-blue-900/30' : 'border-gray-700 bg-gray-900/40'
        ]"
      >
        <div class="font-medium">{{ track.songName }}</div>
        <div class="text-xs text-gray-400">{{ track.artistNames.join(', ') }} - {{ track.albumName }}</div>
      </li>
    </ul>
  </section>
</template>

