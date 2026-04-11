import { createApp } from 'vue'
import App from './App.vue'
import router from './router'
import { uiPlugin } from './plugins/ui'
import './style.css'

createApp(App)
    .use(router)
    .use(uiPlugin)
    .mount('#app')