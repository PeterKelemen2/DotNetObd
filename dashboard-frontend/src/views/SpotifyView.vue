<script setup>
import { onMounted, onUnmounted, watch } from 'vue'
import { RouterView, useRoute, useRouter } from 'vue-router'
import { useSpotifyNavigator } from '@/composables/useSpotifyNavigator'

const KEYS = {
  UP: 'ArrowUp',
  DOWN: 'ArrowDown',
  LEFT: 'ArrowLeft',
  RIGHT: 'ArrowRight',
  PLAY_PAUSE: 'w',
  SHUFFLE: 'q',
  REPEAT: 'e'
}

const route = useRoute()
const router = useRouter()
const spotify = useSpotifyNavigator()

let pollHandle = null
let inactivityHandle = null
const INACTIVITY_REDIRECT_MS = 5000

function startPlaybackPolling() {
  stopPlaybackPolling()
  pollHandle = setInterval(() => {
    void spotify.refreshPlayback().catch(() => {})
  }, 1000)
}

function stopPlaybackPolling() {
  if (pollHandle) {
    clearInterval(pollHandle)
    pollHandle = null
  }
}

function clearInactivityTimer() {
  if (inactivityHandle) {
    clearTimeout(inactivityHandle)
    inactivityHandle = null
  }
}

function startInactivityTimer() {
  clearInactivityTimer()
  inactivityHandle = setTimeout(async () => {
    if (route.name !== 'SpotifyCurrent')
      console.log('Navigating to currently played song due to inactivity...')
      // await router.push('/spotify/current') // Disable during testing
  }, INACTIVITY_REDIRECT_MS)
}

function currentPlaylistId() {
  return route.params.id ?? spotify.selectedPlaylistItem.value?.id ?? spotify.selectedPlaylist.value?.id
}

async function goToSongs() {
  const playlist = spotify.selectedPlaylistItem.value
  if (!playlist?.id) return

  await router.push(`/spotify/playlists/${encodeURIComponent(playlist.id)}/songs`)
}

async function goToCurrentFromSongs() {
  const playlistId = currentPlaylistId()
  if (playlistId) {
    try {
      await spotify.startPlaybackForSelection(playlistId, spotify.trackIndex.value)
    } catch {
      // Surface the error banner from the composable, but still navigate.
    }
  }

  await router.push('/spotify/current')
}

async function handleLeftNavigation() {
  if (route.name === 'SpotifyCurrent') {
    const playlistId = currentPlaylistId()
    if (playlistId) {
      await router.push(`/spotify/playlists/${encodeURIComponent(playlistId)}/songs`)
      return
    }

    await router.push('/spotify/playlists')
    return
  }

  if (route.name === 'SpotifySongs') {
    await router.push('/spotify/playlists')
    return
  }

  await router.push('/spotify')
}

async function onKeyDown(event) {
  startInactivityTimer()

  const key = event.key

  if (key === KEYS.PLAY_PAUSE || key === KEYS.PLAY_PAUSE.toUpperCase()) {
    event.preventDefault()
    await spotify.handlePlayPause()
    return
  }

  if (key === KEYS.SHUFFLE || key === KEYS.SHUFFLE.toUpperCase()) {
    event.preventDefault()
    await spotify.handleShuffleToggle()
    return
  }

  if (key === KEYS.REPEAT || key === KEYS.REPEAT.toUpperCase()) {
    event.preventDefault()
    await spotify.handleRepeatCycle()
    return
  }

  if (key === KEYS.LEFT) {
    event.preventDefault()
    await handleLeftNavigation()
    return
  }

  if (route.name === 'SpotifyPlaylists') {
    if (key === KEYS.UP) {
      event.preventDefault()
      spotify.setPlaylistIndex(spotify.playlistIndex.value - 1)
    } else if (key === KEYS.DOWN) {
      event.preventDefault()
      spotify.setPlaylistIndex(spotify.playlistIndex.value + 1)
    } else if (key === KEYS.RIGHT) {
      event.preventDefault()
      await goToSongs()
    }
    return
  }

  if (route.name === 'SpotifySongs') {
    if (key === KEYS.UP) {
      event.preventDefault()
      spotify.setTrackIndex(spotify.trackIndex.value - 1)
    } else if (key === KEYS.DOWN) {
      event.preventDefault()
      spotify.setTrackIndex(spotify.trackIndex.value + 1)
    } else if (key === KEYS.RIGHT) {
      event.preventDefault()
      await goToCurrentFromSongs()
    }
  }
}

watch(
  () => route.name,
  async nextRouteName => {
    startInactivityTimer()

    if (nextRouteName === 'SpotifyCurrent') {
      await spotify.refreshPlayback()
      startPlaybackPolling()
    } else {
      stopPlaybackPolling()
    }
  },
  { immediate: true }
)

onMounted(() => {
  document.addEventListener('keydown', onKeyDown)
  startInactivityTimer()
})

onUnmounted(() => {
  document.removeEventListener('keydown', onKeyDown)
  stopPlaybackPolling()
  clearInactivityTimer()
})
</script>

<template>
  <div class="max-w-4xl mx-auto p-6 space-y-4 text-gray-100">
    <h1 class="text-2xl font-bold">Spotify</h1>

    <div class="text-sm text-gray-300">
      <span class="font-semibold">Controls:</span>
      Arrows navigate, <span class="font-semibold">W</span> play/pause, <span class="font-semibold">Q</span> shuffle,
      <span class="font-semibold">E</span> repeat (off -> context -> track).
    </div>

    <div v-if="spotify.error.value" class="bg-red-950 border border-red-700 text-red-200 rounded p-3 text-sm">
      {{ spotify.error.value }}
    </div>

    <div v-if="spotify.loading.value" class="text-sm text-gray-300">Loading...</div>

    <RouterView />
  </div>
</template>

