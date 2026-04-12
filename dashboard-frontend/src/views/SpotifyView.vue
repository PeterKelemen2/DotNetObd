<script setup>
import { computed, onMounted, onUnmounted, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import {
  getSpotifyPlaylists,
  getSpotifyPlaylistTracks,
  getSpotifyCurrentPlayback,
  spotifyPause,
  spotifyPlay,
  setSpotifyRepeat,
  setSpotifyShuffle
} from '@/services/apiService'

const KEYS = {
  UP: 'ArrowUp',
  DOWN: 'ArrowDown',
  LEFT: 'ArrowLeft',
  RIGHT: 'ArrowRight',
  PLAY_PAUSE: 'w',
  SHUFFLE: 'q',
  REPEAT: 'e'
}

const STEPS = {
  PLAYLISTS: 'playlists',
  TRACKS: 'tracks',
  NOW_PLAYING: 'nowPlaying'
}

const REPEAT_STATES = ['off', 'context', 'track']

const router = useRouter()

const step = ref(STEPS.PLAYLISTS)
const loading = ref(false)
const error = ref('')

const playlists = ref([])
const playlistIndex = ref(0)

const tracks = ref([])
const trackIndex = ref(0)
const selectedPlaylist = ref(null)

const playback = ref({
  isPlaying: false,
  trackId: null,
  songName: null,
  albumName: null,
  artistNames: [],
  imageUrl: null,
  durationMs: 0,
  progressMs: 0
})

const shuffleEnabled = ref(false)
const repeatState = ref('off')

let pollHandle = null

const selectedPlaylistItem = computed(() => playlists.value[playlistIndex.value] ?? null)
const selectedTrackItem = computed(() => tracks.value[trackIndex.value] ?? null)

function wrapIndex(nextIndex, length) {
  if (length <= 0) return 0
  return (nextIndex + length) % length
}

async function loadPlaylists() {
  loading.value = true
  error.value = ''
  try {
    const response = await getSpotifyPlaylists(50, 0)
    playlists.value = response?.items ?? []
    playlistIndex.value = wrapIndex(playlistIndex.value, playlists.value.length)
  } catch (e) {
    error.value = e?.response?.data?.error ?? 'Failed to load playlists.'
  } finally {
    loading.value = false
  }
}

async function loadTracksForSelectedPlaylist() {
  const playlist = selectedPlaylistItem.value
  if (!playlist?.id) return

  loading.value = true
  error.value = ''
  try {
    const response = await getSpotifyPlaylistTracks(playlist.id, 50, 0)
    tracks.value = response?.items ?? []
    trackIndex.value = wrapIndex(trackIndex.value, tracks.value.length)
    selectedPlaylist.value = playlist
    step.value = STEPS.TRACKS
  } catch (e) {
    error.value = e?.response?.data?.error ?? 'Failed to load tracks.'
  } finally {
    loading.value = false
  }
}

async function refreshPlayback() {
  try {
    const current = await getSpotifyCurrentPlayback()
    playback.value = {
      isPlaying: !!current?.isPlaying,
      trackId: current?.trackId ?? null,
      songName: current?.songName ?? null,
      albumName: current?.albumName ?? null,
      artistNames: current?.artistNames ?? [],
      imageUrl: current?.imageUrl ?? null,
      durationMs: current?.durationMs ?? 0,
      progressMs: current?.progressMs ?? 0
    }
  } catch (e) {
    error.value = e?.response?.data?.error ?? 'Failed to get playback state.'
  }
}

async function handlePlayPause() {
  error.value = ''
  await refreshPlayback()
  try {
    if (playback.value.isPlaying) {
      await spotifyPause()
      playback.value.isPlaying = false
    } else {
      await spotifyPlay()
      playback.value.isPlaying = true
    }
    await refreshPlayback()
  } catch (e) {
    error.value = e?.response?.data?.error ?? 'Failed to toggle play/pause.'
  }
}

async function handleShuffleToggle() {
  error.value = ''
  const nextState = !shuffleEnabled.value
  try {
    await setSpotifyShuffle(nextState)
    shuffleEnabled.value = nextState
  } catch (e) {
    error.value = e?.response?.data?.error ?? 'Failed to toggle shuffle.'
  }
}

async function handleRepeatCycle() {
  error.value = ''
  const currentIndex = REPEAT_STATES.indexOf(repeatState.value)
  const nextMode = REPEAT_STATES[(currentIndex + 1 + REPEAT_STATES.length) % REPEAT_STATES.length]
  try {
    await setSpotifyRepeat(nextMode)
    repeatState.value = nextMode
  } catch (e) {
    error.value = e?.response?.data?.error ?? 'Failed to change repeat mode.'
  }
}

async function enterNowPlaying() {
  error.value = ''
  try {
    const playlistId = selectedPlaylist.value?.id
    if (!playlistId) {
      error.value = 'No playlist selected.'
      return
    }

    await spotifyPlay({
      contextUri: `spotify:playlist:${playlistId}`,
      offsetPosition: trackIndex.value
    })
    await refreshPlayback()
    step.value = STEPS.NOW_PLAYING
  } catch (e) {
    error.value = e?.response?.data?.error ?? 'Failed to start playback.'
  }
}

function goBackOneStep() {
  if (step.value === STEPS.NOW_PLAYING) {
    step.value = STEPS.TRACKS
    return
  }
  if (step.value === STEPS.TRACKS) {
    step.value = STEPS.PLAYLISTS
    return
  }
  router.push('/')
}

async function onKeyDown(event) {
  const key = event.key

  if (key === KEYS.PLAY_PAUSE || key === KEYS.PLAY_PAUSE.toUpperCase()) {
    event.preventDefault()
    await handlePlayPause()
    return
  }

  if (key === KEYS.SHUFFLE || key === KEYS.SHUFFLE.toUpperCase()) {
    event.preventDefault()
    await handleShuffleToggle()
    return
  }

  if (key === KEYS.REPEAT || key === KEYS.REPEAT.toUpperCase()) {
    event.preventDefault()
    await handleRepeatCycle()
    return
  }

  if (key === KEYS.LEFT) {
    event.preventDefault()
    goBackOneStep()
    return
  }

  if (step.value === STEPS.PLAYLISTS) {
    if (key === KEYS.UP) {
      event.preventDefault()
      playlistIndex.value = wrapIndex(playlistIndex.value - 1, playlists.value.length)
    } else if (key === KEYS.DOWN) {
      event.preventDefault()
      playlistIndex.value = wrapIndex(playlistIndex.value + 1, playlists.value.length)
    } else if (key === KEYS.RIGHT) {
      event.preventDefault()
      await loadTracksForSelectedPlaylist()
    }
    return
  }

  if (step.value === STEPS.TRACKS) {
    if (key === KEYS.UP) {
      event.preventDefault()
      trackIndex.value = wrapIndex(trackIndex.value - 1, tracks.value.length)
    } else if (key === KEYS.DOWN) {
      event.preventDefault()
      trackIndex.value = wrapIndex(trackIndex.value + 1, tracks.value.length)
    } else if (key === KEYS.RIGHT) {
      event.preventDefault()
      await enterNowPlaying()
    }
  }
}

function startPlaybackPolling() {
  stopPlaybackPolling()
  pollHandle = setInterval(() => {
    refreshPlayback()
  }, 1000)
}

function stopPlaybackPolling() {
  if (pollHandle) {
    clearInterval(pollHandle)
    pollHandle = null
  }
}

watch(step, async (nextStep) => {
  if (nextStep === STEPS.NOW_PLAYING) {
    await refreshPlayback()
    startPlaybackPolling()
  } else {
    stopPlaybackPolling()
  }
})

onMounted(async () => {
  document.addEventListener('keydown', onKeyDown)
  await loadPlaylists()
})

onUnmounted(() => {
  document.removeEventListener('keydown', onKeyDown)
  stopPlaybackPolling()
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

    <div v-if="error" class="bg-red-950 border border-red-700 text-red-200 rounded p-3 text-sm">
      {{ error }}
    </div>

    <div v-if="loading" class="text-sm text-gray-300">Loading...</div>

    <section v-if="step === STEPS.PLAYLISTS" class="space-y-2">
      <h2 class="text-lg font-semibold">Playlists</h2>
      <div v-if="playlists.length === 0" class="text-sm text-gray-400">No playlists found.</div>
      <ul class="space-y-1">
        <li
          v-for="(playlist, idx) in playlists"
          :key="playlist.id"
          :class="[
            'rounded px-3 py-2 border',
            idx === playlistIndex ? 'border-green-400 bg-green-900/30' : 'border-gray-700 bg-gray-900/40'
          ]"
        >
          <div class="font-medium">{{ playlist.name }}</div>
          <div class="text-xs text-gray-400">Tracks: {{ playlist.trackCount }}</div>
        </li>
      </ul>
    </section>

    <section v-if="step === STEPS.TRACKS" class="space-y-2">
      <h2 class="text-lg font-semibold">Tracks - {{ selectedPlaylist?.name }}</h2>
      <div v-if="tracks.length === 0" class="text-sm text-gray-400">No tracks found in this playlist.</div>
      <ul class="space-y-1">
        <li
          v-for="(track, idx) in tracks"
          :key="`${track.id}-${idx}`"
          :class="[
            'rounded px-3 py-2 border',
            idx === trackIndex ? 'border-blue-400 bg-blue-900/30' : 'border-gray-700 bg-gray-900/40'
          ]"
        >
          <div class="font-medium">{{ track.songName }}</div>
          <div class="text-xs text-gray-400">{{ track.artistNames.join(', ') }} - {{ track.albumName }}</div>
        </li>
      </ul>
    </section>

    <section v-if="step === STEPS.NOW_PLAYING" class="space-y-4">
      <h2 class="text-lg font-semibold">Now Playing</h2>
      <div class="grid grid-cols-1 md:grid-cols-[240px_1fr] gap-4">
        <div class="rounded border border-gray-700 bg-gray-900/40 p-3">
          <img
            v-if="playback.imageUrl"
            :src="playback.imageUrl"
            alt="Album cover"
            class="w-full aspect-square object-cover rounded"
          />
          <div v-else class="w-full aspect-square rounded bg-gray-800 grid place-items-center text-sm text-gray-400">
            No image
          </div>
        </div>

        <div class="rounded border border-gray-700 bg-gray-900/40 p-4 space-y-2">
          <div class="text-sm text-gray-400">Status: <span class="text-white">{{ playback.isPlaying ? 'Playing' : 'Paused' }}</span></div>
          <div class="text-xl font-semibold">{{ playback.songName ?? selectedTrackItem?.songName ?? 'No track' }}</div>
          <div class="text-sm text-gray-300">{{ (playback.artistNames?.length ? playback.artistNames.join(', ') : selectedTrackItem?.artistNames?.join(', ')) ?? 'Unknown artist' }}</div>
          <div class="text-sm text-gray-400">{{ playback.albumName ?? selectedTrackItem?.albumName ?? 'Unknown album' }}</div>

          <div class="pt-2 text-sm text-gray-200">
            <div>Shuffle: <span class="font-semibold">{{ shuffleEnabled ? 'On' : 'Off' }}</span></div>
            <div>Repeat: <span class="font-semibold">{{ repeatState }}</span></div>
          </div>
        </div>
      </div>
    </section>
  </div>
</template>

