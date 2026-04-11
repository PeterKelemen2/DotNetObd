import { createRouter, createWebHistory } from 'vue-router'

import DashboardView from '@/views/DashboardView.vue'
import SettingsView from '@/views/SettingsView.vue'
import ComponentLibraryView from "@/views/ComponentLibraryView.vue";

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
    }
]

const router = createRouter({
    history: createWebHistory(),
    routes
})

export default router