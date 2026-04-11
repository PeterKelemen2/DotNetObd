<script setup>
import { computed } from 'vue'

/**
 * AppButton — reusable button component
 *
 * Props:
 *   variant   — 'primary' | 'secondary' | 'ghost' | 'danger'
 *   size      — 'sm' | 'md' | 'lg'
 *   type      — native button type
 *   disabled  — disables the button
 *   loading   — shows spinner and locks interaction
 *   fullWidth — stretches to container width
 *
 * Emits:
 *   click — forwarded native click (only when enabled)
 *
 * Slots:
 *   default — button label / content
 *   icon-left / icon-right — optional icon slots
 */
const props = defineProps({
  variant: {
    type: String,
    default: 'primary',
    validator: (v) => ['primary', 'secondary', 'ghost', 'danger'].includes(v),
  },
  size: {
    type: String,
    default: 'md',
    validator: (v) => ['sm', 'md', 'lg'].includes(v),
  },
  type:      { type: String,  default: 'button' },
  disabled:  { type: Boolean, default: false },
  loading:   { type: Boolean, default: false },
  fullWidth: { type: Boolean, default: false },
})

const emit = defineEmits(['click'])

const variantClasses = computed(() => ({
  primary:   [
    'bg-brand text-white',
    'hover:bg-brand-hover active:bg-brand-dark',
    'focus-visible:ring-2 focus-visible:ring-brand/50 focus-visible:ring-offset-2',
    'shadow-sm hover:shadow-md',
  ],
  secondary: [
    'bg-white text-brand-dark border border-brand/30',
    'hover:bg-brand/8 active:bg-brand/15',
    'focus-visible:ring-2 focus-visible:ring-brand/40 focus-visible:ring-offset-2',
    'shadow-sm',
  ],
  ghost: [
    'bg-transparent text-brand',
    'hover:bg-brand/10 active:bg-brand/20',
    'focus-visible:ring-2 focus-visible:ring-brand/40 focus-visible:ring-offset-2',
  ],
  danger: [
    'bg-red-500 text-white',
    'hover:bg-red-600 active:bg-red-700',
    'focus-visible:ring-2 focus-visible:ring-red-400/50 focus-visible:ring-offset-2',
    'shadow-sm hover:shadow-md',
  ],
}[props.variant]))

const sizeClasses = computed(() => ({
  sm: 'px-3.5 py-1.5 text-xs rounded-xl gap-1.5',
  md: 'px-5    py-2.5 text-sm rounded-xl gap-2',
  lg: 'px-7    py-3.5 text-base rounded-2xl gap-2.5',
}[props.size]))

const isDisabled = computed(() => props.disabled || props.loading)
</script>

<template>
  <button
    :type="type"
    :disabled="isDisabled"
    :aria-disabled="isDisabled"
    :aria-busy="loading"
    :class="[
      'inline-flex items-center justify-center font-medium',
      'transition-all duration-200 ease-out',
      'outline-none cursor-pointer select-none',
      'disabled:opacity-50 disabled:cursor-not-allowed disabled:pointer-events-none',
      fullWidth && 'w-full',
      ...variantClasses,
      sizeClasses,
    ]"
    @click="!isDisabled && emit('click', $event)"
  >
    <!-- Left icon slot -->
    <span v-if="$slots['icon-left'] && !loading" aria-hidden="true">
      <slot name="icon-left" />
    </span>

    <!-- Loading spinner -->
    <svg
      v-if="loading"
      class="animate-spin shrink-0"
      :class="size === 'sm' ? 'w-3.5 h-3.5' : size === 'lg' ? 'w-5 h-5' : 'w-4 h-4'"
      xmlns="http://www.w3.org/2000/svg"
      fill="none"
      viewBox="0 0 24 24"
      aria-hidden="true"
    >
      <circle class="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" stroke-width="4" />
      <path
        class="opacity-75"
        fill="currentColor"
        d="M4 12a8 8 0 018-8V0C5.373 0 22 12 22 12h-4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z"
      />
    </svg>

    <!-- Default label -->
    <slot />

    <!-- Right icon slot -->
    <span v-if="$slots['icon-right'] && !loading" aria-hidden="true">
      <slot name="icon-right" />
    </span>
  </button>
</template>

