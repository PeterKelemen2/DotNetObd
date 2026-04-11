<script setup>
import { computed, useId } from 'vue'

/**
 * AppInput — reusable text input component
 *
 * Props:
 *   modelValue  — v-model binding
 *   label       — visible label text
 *   placeholder — placeholder text
 *   hint        — helper text shown below the input
 *   error       — error message (activates error state)
 *   type        — native input type
 *   disabled    — disables the field
 *   required    — marks the field as required
 *   id          — override auto-generated id
 *
 * Emits:
 *   update:modelValue — v-model sync
 *   blur              — native blur event
 *   focus             — native focus event
 */
const props = defineProps({
  modelValue:  { type: String,  default: '' },
  label:       { type: String,  default: '' },
  placeholder: { type: String,  default: '' },
  hint:        { type: String,  default: '' },
  error:       { type: String,  default: '' },
  type:        { type: String,  default: 'text' },
  disabled:    { type: Boolean, default: false },
  required:    { type: Boolean, default: false },
  id:          { type: String,  default: '' },
})

const emit = defineEmits(['update:modelValue', 'blur', 'focus'])

const autoId = useId()
const inputId = computed(() => props.id || autoId)

const hasError = computed(() => !!props.error)

const inputClasses = computed(() => [
  'w-full bg-white text-sm text-gray-800 placeholder-gray-400',
  'border rounded-xl px-4 py-2.5',
  'outline-none transition-all duration-200',
  'disabled:bg-surface disabled:text-gray-400 disabled:cursor-not-allowed',
  hasError.value
    ? 'border-red-400 focus:border-red-500 focus:ring-2 focus:ring-red-400/30'
    : 'border-gray-200 hover:border-brand/50 focus:border-brand focus:ring-2 focus:ring-brand/25',
])
</script>

<template>
  <div class="flex flex-col gap-1.5">
    <!-- Label -->
    <label
      v-if="label"
      :for="inputId"
      :class="[
        'text-sm font-medium',
        hasError ? 'text-red-600' : 'text-gray-700',
      ]"
    >
      {{ label }}
      <span v-if="required" class="text-red-500 ml-0.5" aria-hidden="true">*</span>
    </label>

    <!-- Input wrapper (for potential prefix/suffix icons) -->
    <div class="relative">
      <!-- Prefix slot -->
      <span
        v-if="$slots.prefix"
        class="absolute left-3 top-1/2 -translate-y-1/2 text-gray-400 pointer-events-none"
        aria-hidden="true"
      >
        <slot name="prefix" />
      </span>

      <input
        :id="inputId"
        :type="type"
        :value="modelValue"
        :placeholder="placeholder"
        :disabled="disabled"
        :required="required"
        :aria-invalid="hasError"
        :aria-describedby="
          (hasError && `${inputId}-error`) ||
          (hint && `${inputId}-hint`) ||
          undefined
        "
        :class="[
          ...inputClasses,
          $slots.prefix  && 'pl-9',
          $slots.suffix  && 'pr-9',
        ]"
        @input="emit('update:modelValue', $event.target.value)"
        @blur="emit('blur', $event)"
        @focus="emit('focus', $event)"
      />

      <!-- Suffix slot -->
      <span
        v-if="$slots.suffix"
        class="absolute right-3 top-1/2 -translate-y-1/2 text-gray-400 pointer-events-none"
        aria-hidden="true"
      >
        <slot name="suffix" />
      </span>
    </div>

    <!-- Error message -->
    <Transition name="fade">
      <p
        v-if="hasError"
        :id="`${inputId}-error`"
        role="alert"
        class="text-xs text-red-600 flex items-center gap-1"
      >
        <!-- error icon -->
        <svg class="w-3.5 h-3.5 shrink-0" viewBox="0 0 20 20" fill="currentColor" aria-hidden="true">
          <path fill-rule="evenodd" d="M18 10a8 8 0 11-16 0 8 8 0 0116 0zm-8-5a.75.75 0 01.75.75v4.5a.75.75 0 01-1.5 0v-4.5A.75.75 0 0110 5zm0 10a1 1 0 100-2 1 1 0 000 2z" clip-rule="evenodd" />
        </svg>
        {{ error }}
      </p>
      <!-- Hint message -->
      <p
        v-else-if="hint"
        :id="`${inputId}-hint`"
        class="text-xs text-gray-500"
      >
        {{ hint }}
      </p>
    </Transition>
  </div>
</template>

