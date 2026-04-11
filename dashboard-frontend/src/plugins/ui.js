/**
 * UI Plugin — globally registers all base UI components.
 *
 * Usage in main.js:
 *   import { uiPlugin } from '@/plugins/ui'
 *   createApp(App).use(uiPlugin).mount('#app')
 *
 * After that you can use <AppButton />, <AppInput />, <AppCard />,
 * <AppModal /> anywhere without importing them manually.
 *
 * TIP: For large apps prefer per-file imports from '@/components/ui'
 *      to keep bundles small via tree-shaking.
 */
import AppButton from '@/components/ui/AppButton.vue'
import AppInput  from '@/components/ui/AppInput.vue'
import AppCard   from '@/components/ui/AppCard.vue'
import AppModal  from '@/components/ui/AppModal.vue'

const components = { AppButton, AppInput, AppCard, AppModal }

export const uiPlugin = {
  install(app) {
    for (const [name, component] of Object.entries(components)) {
      app.component(name, component)
    }
  },
}

