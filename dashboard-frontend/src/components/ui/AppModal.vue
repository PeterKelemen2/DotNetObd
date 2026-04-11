<script setup>
import { watch, onUnmounted } from 'vue'

/**
 * AppModal — centered dialog with animated overlay
 *
 * Props:
 *   modelValue — v-model open state (Boolean)
 *   title      — modal heading
 *   size       — 'sm' | 'md' | 'lg' | 'xl' | 'full'
 *   closable   — whether ESC / overlay click / × button can close it
 *
 * Emits:
 *   update:modelValue — v-model sync
 *   close             — fired when the modal is dismissed
 *
 * Slots:
 *   default — modal body
 *   footer  — action bar at the bottom
 */
const props = defineProps({
  modelValue: { type: Boolean, default: false },
  title:      { type: String,  default: '' },
  size: {
    type: String,
    default: 'md',
    validator: (v) => ['sm', 'md', 'lg', 'xl', 'full'].includes(v),
  },
  closable: { type: Boolean, default: true },
})

const emit = defineEmits(['update:modelValue', 'close'])

const sizeClass = {
  sm:   'max-w-sm',
  md:   'max-w-lg',
  lg:   'max-w-2xl',
  xl:   'max-w-4xl',
  full: 'max-w-full mx-4',
}

function close() {
  if (!props.closable) return
  emit('update:modelValue', false)
  emit('close')
}

function handleKey(e) {
  if (e.key === 'Escape') close()
}

watch(
  () => props.modelValue,
  (open) => {
    if (open) {
      document.addEventListener('keydown', handleKey)
      document.body.style.overflow = 'hidden'
    } else {
      document.removeEventListener('keydown', handleKey)
      document.body.style.overflow = ''
    }
  },
)

onUnmounted(() => {
  document.removeEventListener('keydown', handleKey)
  document.body.style.overflow = ''
})
</script>

<template>
  <Teleport to="body">
    <!-- Backdrop — own fixed layer so it always fills the viewport -->
    <Transition name="fade">
      <div
        v-if="modelValue"
        class="fixed inset-0 z-50 bg-black/40 backdrop-blur-[2px]"
        @click="close"
        aria-hidden="true"
      />
    </Transition>

    <!-- Panel layer — pointer-events-none so backdrop clicks pass through -->
    <Transition name="modal">
      <div
        v-if="modelValue"
        class="fixed inset-0 z-50 flex items-center justify-center p-4 sm:p-6 pointer-events-none"
        role="dialog"
        aria-modal="true"
        :aria-labelledby="title ? 'modal-title' : undefined"
      >
        <!-- Panel -->
        <div
          class="modal-panel pointer-events-auto bg-white rounded-2xl shadow-[var(--shadow-modal)] w-full flex flex-col max-h-[90vh]"
          :class="sizeClass[size]"
        >
          <!-- Header -->
          <div class="flex items-center justify-between px-6 py-4 border-b border-gray-100 shrink-0">
            <h2
              v-if="title"
              id="modal-title"
              class="text-lg font-semibold text-gray-900 leading-snug"
            >
              {{ title }}
            </h2>
            <div v-else />

            <!-- Close button -->
            <button
              v-if="closable"
              type="button"
              class="
                -mr-1 p-1.5 rounded-lg text-gray-400
                hover:text-gray-600 hover:bg-gray-100
                focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand/40
                transition-colors duration-150
              "
              aria-label="Close modal"
              @click="close"
            >
              <svg class="w-5 h-5" viewBox="0 0 20 20" fill="currentColor" aria-hidden="true">
                <path d="M6.28 5.22a.75.75 0 00-1.06 1.06L8.94 10l-3.72 3.72a.75.75 0 101.06 1.06L10 11.06l3.72 3.72a.75.75 0 101.06-1.06L11.06 10l3.72-3.72a.75.75 0 00-1.06-1.06L10 8.94 6.28 5.22z" />
              </svg>
            </button>
          </div>

          <!-- Body (scrollable) -->
          <div class="px-6 py-5 overflow-y-auto">
            <slot />
          </div>

          <!-- Footer -->
          <div
            v-if="$slots.footer"
            class="px-6 py-4 border-t border-gray-100 bg-gray-50/60 rounded-b-2xl shrink-0"
          >
            <slot name="footer" />
          </div>
        </div>
      </div>
    </Transition>
  </Teleport>
</template>

