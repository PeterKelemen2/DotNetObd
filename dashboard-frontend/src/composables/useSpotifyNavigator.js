import { computed, ref } from 'vue'
import {
  getSpotifyPlaylists,
  getSpotifyPlaylistTracks,
  getSpotifyCurrentPlayback,
  spotifyPause,
  spotifyPlay,
  setSpotifyRepeat,
  setSpotifyShuffle
} from '@/services/apiService'

const REPEAT_STATES = ['off', 'context', 'track']
const ACTION_RETRY_DELAY_MS = 100
const ACTION_MAX_ATTEMPTS = 3
const STORAGE_KEYS = {
  playlistIndex: 'spotify.playlistIndex',
  trackIndex: 'spotify.trackIndex'
}

function readStoredIndex(key) {
  if (typeof window === 'undefined') return 0

  const raw = window.localStorage.getItem(key)
  if (raw == null) return 0

  const parsed = Number.parseInt(raw, 10)
  return Number.isFinite(parsed) && parsed >= 0 ? parsed : 0
}

function writeStoredIndex(key, value) {
  if (typeof window === 'undefined') return
  window.localStorage.setItem(key, String(Math.max(0, value)))
}

const loading = ref(false)
const error = ref('')

const playlists = ref([])
const playlistIndex = ref(readStoredIndex(STORAGE_KEYS.playlistIndex))

const tracks = ref([])
const trackIndex = ref(readStoredIndex(STORAGE_KEYS.trackIndex))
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

const actionQueue = []
let isProcessingQueue = false

const selectedPlaylistItem = computed(() => playlists.value[playlistIndex.value] ?? null)
const selectedTrackItem = computed(() => tracks.value[trackIndex.value] ?? null)

function wrapIndex(nextIndex, length) {
  if (length <= 0) return 0
  return (nextIndex + length) % length
}

function sleep(ms) {
  return new Promise(resolve => setTimeout(resolve, ms))
}

function getApiErrorMessage(errorResponse, fallback) {
  return errorResponse?.response?.data?.error ?? fallback
}

function setPlaylistIndex(nextIndex) {
  playlistIndex.value = wrapIndex(nextIndex, playlists.value.length)
  writeStoredIndex(STORAGE_KEYS.playlistIndex, playlistIndex.value)
}

function setTrackIndex(nextIndex) {
  trackIndex.value = wrapIndex(nextIndex, tracks.value.length)
  writeStoredIndex(STORAGE_KEYS.trackIndex, trackIndex.value)
}

function enqueueAction(action, fallbackError) {
  return new Promise((resolve, reject) => {
    actionQueue.push({ action, fallbackError, resolve, reject })
    void processActionQueue()
  })
}

async function processActionQueue() {
  if (isProcessingQueue) return
  isProcessingQueue = true

  try {
    while (actionQueue.length > 0) {
      const queued = actionQueue[0]
      const actionLabel = queued.fallbackError ?? 'spotify-action'
      let lastError = null

      for (let attempt = 1; attempt <= ACTION_MAX_ATTEMPTS; attempt += 1) {
        try {
          const result = await queued.action()
          console.info(`[SpotifyQueue] Action succeeded: ${actionLabel} (attempt ${attempt}/${ACTION_MAX_ATTEMPTS})`)
          queued.resolve(result)
          lastError = null
          break
        } catch (e) {
          lastError = e
          if (attempt < ACTION_MAX_ATTEMPTS) {
            console.warn(`[SpotifyQueue] Retrying action: ${actionLabel} (next attempt ${attempt + 1}/${ACTION_MAX_ATTEMPTS})`, e)
            await sleep(ACTION_RETRY_DELAY_MS)
          }
        }
      }

      actionQueue.shift()
      console.info(`[SpotifyQueue] Action removed from queue: ${actionLabel}. Remaining: ${actionQueue.length}`)

      if (lastError) {
        error.value = getApiErrorMessage(lastError, queued.fallbackError)
        queued.reject(lastError)
      }
    }
  } finally {
    isProcessingQueue = false
  }
}

async function loadPlaylists() {
  loading.value = true
  error.value = ''
  try {
    const response = await getSpotifyPlaylists(50, 0)
    playlists.value = response?.items ?? []
    setPlaylistIndex(playlistIndex.value)
    return playlists.value
  } catch (e) {
    error.value = getApiErrorMessage(e, 'Failed to load playlists.')
    throw e
  } finally {
    loading.value = false
  }
}

async function loadTracksForPlaylist(playlistId, preferredTrackIndex = trackIndex.value) {
  if (!playlistId) return []

  loading.value = true
  error.value = ''
  try {
    const response = await getSpotifyPlaylistTracks(playlistId, 50, 0)
    tracks.value = response?.items ?? []
    setTrackIndex(preferredTrackIndex)

    const found = playlists.value.find(p => p.id === playlistId)
    selectedPlaylist.value = found ?? selectedPlaylist.value ?? { id: playlistId, name: playlistId }

    return tracks.value
  } catch (e) {
    error.value = getApiErrorMessage(e, 'Failed to load tracks.')
    throw e
  } finally {
    loading.value = false
  }
}

function setSelectedPlaylistById(playlistId) {
  const idx = playlists.value.findIndex(p => p.id === playlistId)
  if (idx >= 0) {
    playlistIndex.value = idx
    writeStoredIndex(STORAGE_KEYS.playlistIndex, playlistIndex.value)
    selectedPlaylist.value = playlists.value[idx]
  }
}

async function fetchPlaybackState() {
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

  if (typeof current?.shuffleState === 'boolean')
    shuffleEnabled.value = current.shuffleState

  if (typeof current?.repeatState === 'string' && REPEAT_STATES.includes(current.repeatState))
    repeatState.value = current.repeatState
}

async function refreshPlayback() {
  return enqueueAction(fetchPlaybackState, 'Failed to get playback state.')
}

async function handlePlayPause() {
  error.value = ''

  try {
    await enqueueAction(async () => {
      const wasPlaying = playback.value.isPlaying

      if (wasPlaying) {
        await spotifyPause()
        playback.value.isPlaying = false
      } else {
        await spotifyPlay()
        playback.value.isPlaying = true
      }

      // Keep command handling robust even when playback-state reads are flaky.
      try {
        await fetchPlaybackState()
      } catch {
        // Ignore refresh failures here; command already executed.
      }
    }, 'Failed to toggle play/pause.')
  } catch (e) {
    error.value = getApiErrorMessage(e, 'Failed to toggle play/pause.')
    throw e
  }
}

async function handleShuffleToggle() {
  error.value = ''
  const nextState = !shuffleEnabled.value
  try {
    await setSpotifyShuffle(nextState)
    shuffleEnabled.value = nextState
  } catch (e) {
    error.value = getApiErrorMessage(e, 'Failed to toggle shuffle.')
    throw e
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
    error.value = getApiErrorMessage(e, 'Failed to change repeat mode.')
    throw e
  }
}

async function startPlaybackForSelection(playlistId, offsetPosition) {
  error.value = ''
  try {
    await spotifyPlay({
      contextUri: `spotify:playlist:${playlistId}`,
      offsetPosition
    })

    // Playback may start even if state fetch fails; do not treat that as fatal.
    try {
      await refreshPlayback()
    } catch {
      // Ignore refresh failure.
    }
  } catch (e) {
    error.value = getApiErrorMessage(e, 'Failed to start playback.')
    throw e
  }
}

export function useSpotifyNavigator() {
  return {
    REPEAT_STATES,
    loading,
    error,
    playlists,
    playlistIndex,
    tracks,
    trackIndex,
    selectedPlaylist,
    playback,
    shuffleEnabled,
    repeatState,
    selectedPlaylistItem,
    selectedTrackItem,
    getApiErrorMessage,
    setPlaylistIndex,
    setTrackIndex,
    setSelectedPlaylistById,
    loadPlaylists,
    loadTracksForPlaylist,
    refreshPlayback,
    handlePlayPause,
    handleShuffleToggle,
    handleRepeatCycle,
    startPlaybackForSelection
  }
}

