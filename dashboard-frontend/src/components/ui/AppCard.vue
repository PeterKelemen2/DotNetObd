<script setup>
import { computed } from 'vue'

/**
 * AppCard — rounded card container with subtle shadow
 *
 * Props:
 *   title    — optional card heading
 *   subtitle — optional secondary heading text
 *   padding  — 'none' | 'sm' | 'md' | 'lg'
 *   hoverable — adds lift effect on hover
 *   bordered  — shows a border instead of shadow-only style
 *
 * Slots:
 *   default  — card body content
 *   header   — fully custom header (overrides title/subtitle)
 *   footer   — card footer area
 *   actions  — top-right action area (rendered beside the title)
 */
const props = defineProps({
  title:     { type: String,  default: '' },
  subtitle:  { type: String,  default: '' },
  padding:   {
    type: String,
    default: 'md',
    validator: (v) => ['none', 'sm', 'md', 'lg'].includes(v),
  },
  hoverable: { type: Boolean, default: false },
  bordered:  { type: Boolean, default: false },
})

const paddingClass = computed(() => ({
  none: '',
  sm:   'p-4',
  md:   'p-6',
  lg:   'p-8',
}[props.padding]))

const hasHeader = computed(() =>
  props.title || props.subtitle || !!useSlots().header || !!useSlots().actions,
)

import { useSlots } from 'vue'
const slots = useSlots()
</script>

<template>
  <div
    :class="[
      'bg-white rounded-2xl',
      'transition-all duration-200',
      bordered ? 'border border-gray-200' : 'shadow-[var(--shadow-card)]',
      hoverable && 'hover:-translate-y-0.5 hover:shadow-lg cursor-pointer',
    ]"
  >
    <!-- Custom header slot takes full priority -->
    <div
      v-if="slots.header"
      :class="['border-b border-gray-100', paddingClass]"
    >
      <slot name="header" />
    </div>

    <!-- Auto header: title + subtitle + actions -->
    <div
      v-else-if="title || subtitle || slots.actions"
      :class="[
        'flex items-start justify-between gap-4',
        'border-b border-gray-100',
        paddingClass,
      ]"
    >
      <div class="min-w-0">
        <h3 v-if="title" class="text-base font-semibold text-gray-900 leading-snug">
          {{ title }}
        </h3>
        <p v-if="subtitle" class="text-sm text-gray-500 mt-0.5">
          {{ subtitle }}
        </p>
      </div>

      <div v-if="slots.actions" class="shrink-0">
        <slot name="actions" />
      </div>
    </div>

    <!-- Body -->
    <div :class="paddingClass">
      <slot />
    </div>

    <!-- Footer -->
    <div
      v-if="slots.footer"
      :class="[
        'border-t border-gray-100',
        padding !== 'none' ? 'px-6 py-4' : '',
      ]"
    >
      <slot name="footer" />
    </div>
  </div>
</template>

