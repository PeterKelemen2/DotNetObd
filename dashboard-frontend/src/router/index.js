import { createRouter, createWebHistory } from 'vue-router'

import DashboardView from '@/views/DashboardView.vue'
import SettingsView from '@/views/SettingsView.vue'
import ComponentLibraryView from "@/views/ComponentLibraryView.vue";
import DashComponentLibraryView from "@/views/DashComponentLibraryView.vue";
import DashTestView from "@/views/DashTestView.vue";
import SpotifyView from "@/views/SpotifyView.vue";
import SpotifyPlaylistsView from '@/views/spotify/SpotifyPlaylistsView.vue'
import SpotifySongsView from '@/views/spotify/SpotifySongsView.vue'
import SpotifyCurrentView from '@/views/spotify/SpotifyCurrentView.vue'

const routes = [
    {
        path: '/',
        name: 'Dashboard',
        component: DashboardView
    },
    {
        path: '/settings',
        name: 'Settings',
        component: SettingsView
    },
    {
        path: '/components',
        name: 'Component Library',
        component: ComponentLibraryView
    },
    {
        path: '/dash-components',
        name: 'Dashboard Component Library',
        component: DashComponentLibraryView
    },
    {
        path: '/dash-test',
        name: 'Dashboard Test',
        component: DashTestView
    },
    {
        path: '/spotify',
        name: 'Spotify',
        component: SpotifyView,
        redirect: '/spotify/playlists',
        children: [
            {
                path: 'playlists',
                name: 'SpotifyPlaylists',
                component: SpotifyPlaylistsView
            },
            {
                path: 'playlists/:id',
                redirect: to => `/spotify/playlists/${encodeURIComponent(String(to.params.id ?? ''))}/songs`
            },
            {
                path: 'playlists/:id/songs',
                name: 'SpotifySongs',
                component: SpotifySongsView
            },
            {
                path: 'current',
                name: 'SpotifyCurrent',
                component: SpotifyCurrentView
            }
        ]
    }
]

const router = createRouter({
    history: createWebHistory(),
    routes
})

export default router