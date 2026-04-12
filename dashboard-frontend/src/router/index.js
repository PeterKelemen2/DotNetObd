import { createRouter, createWebHistory } from 'vue-router'

import DashboardView from '@/views/DashboardView.vue'
import SettingsView from '@/views/SettingsView.vue'
import ComponentLibraryView from "@/views/ComponentLibraryView.vue";
import DashComponentLibraryView from "@/views/DashComponentLibraryView.vue";
import DashTestView from "@/views/DashTestView.vue";
import SpotifyView from "@/views/SpotifyView.vue";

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
        component: SpotifyView
    }
]

const router = createRouter({
    history: createWebHistory(),
    routes
})

export default router