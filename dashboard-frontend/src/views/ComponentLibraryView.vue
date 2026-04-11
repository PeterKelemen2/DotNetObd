<script setup>
import { ref } from 'vue'

// ── AppButton state ──────────────────────────────────────────────────────────
const loadingBtn = ref(false)
function simulateLoad() {
  loadingBtn.value = true
  setTimeout(() => (loadingBtn.value = false), 2000)
}

// ── AppInput state ───────────────────────────────────────────────────────────
const inputNormal   = ref('')
const inputEmail    = ref('')
const inputError    = ref('wrong@')
const inputDisabled = ref('Cannot edit this')

// ── AppModal state ───────────────────────────────────────────────────────────
const modalSm      = ref(false)
const modalMd      = ref(false)
const modalLg      = ref(false)
const confirmModal = ref(false)

// ── Notification helper ──────────────────────────────────────────────────────
const toast = ref(null)
function notify(msg) {
  toast.value = msg
  setTimeout(() => (toast.value = null), 2500)
}

// ── Code snippets ────────────────────────────────────────────────────────────
const buttonCode = `<!-- Variants -->
<AppButton variant="primary">Save</AppButton>
<AppButton variant="secondary">Cancel</AppButton>
<AppButton variant="ghost">Learn more</AppButton>
<AppButton variant="danger">Delete</AppButton>

<!-- Sizes -->
<AppButton size="sm">Small</AppButton>
<AppButton size="lg">Large</AppButton>

<!-- Loading / disabled -->
<AppButton :loading="isSaving">Saving…</AppButton>
<AppButton disabled>Not allowed</AppButton>

<!-- Icon slots -->
<AppButton>
  <template #icon-left><SearchIcon /></template>
  Search
</AppButton>

<!-- Full width -->
<AppButton full-width>Submit form</AppButton>`

const inputCode = `<!-- Basic usage with v-model -->
<AppInput v-model="email" label="Email" type="email" />

<!-- With hint text -->
<AppInput v-model="user" label="Username" hint="Visible to others" />

<!-- Error state -->
<AppInput v-model="email" label="Email" error="Invalid email address" />

<!-- Disabled -->
<AppInput v-model="value" label="Port" disabled />

<!-- Prefix / suffix slots -->
<AppInput v-model="query" label="Search">
  <template #prefix><SearchIcon /></template>
</AppInput>`

const cardCode = `<!-- Basic -->
<AppCard title="Speed" subtitle="km/h">
  <p>Content goes here</p>
</AppCard>

<!-- Hoverable + bordered -->
<AppCard hoverable bordered>
  <p>Clickable card</p>
</AppCard>

<!-- All named slots -->
<AppCard title="Settings">
  <template #actions>
    <AppButton size="sm" variant="ghost">Edit</AppButton>
  </template>

  <p>Body content</p>

  <template #footer>
    <AppButton>Save</AppButton>
  </template>
</AppCard>`

const modalCode = `<script setup>
const open = ref(false)
<\/script>

<template>
  <!-- Trigger -->
  <AppButton @click="open = true">Open Modal</AppButton>

  <!-- Modal (rendered in <body> via Teleport) -->
  <AppModal v-model="open" title="Edit Settings" size="md">
    <AppInput v-model="name" label="Device name" />

    <template #footer>
      <div class="flex justify-end gap-2">
        <AppButton variant="secondary" @click="open = false">Cancel</AppButton>
        <AppButton @click="save">Save</AppButton>
      </div>
    </template>
  </AppModal>
</template>`

const radii = [
  { name: 'sm',  value: '6px'  },
  { name: 'md',  value: '8px'  },
  { name: 'lg',  value: '12px' },
  { name: 'xl',  value: '16px' },
  { name: '2xl', value: '20px' },
  { name: '3xl', value: '24px' },
]
</script>

<template>
  <div class="min-h-screen bg-[#f6faf9] font-sans">

    <!-- ── Page header ──────────────────────────────────────────────────────── -->
    <header class="bg-white border-b border-gray-100 sticky top-0 z-40 shadow-[0_1px_4px_0_rgb(0_0_0/0.06)]">
      <div class="max-w-6xl mx-auto px-6 py-4 flex items-center gap-3">
        <span class="w-8 h-8 rounded-xl bg-brand flex items-center justify-center">
          <svg class="w-4 h-4 text-white" viewBox="0 0 20 20" fill="currentColor">
            <path d="M3 4a1 1 0 000 2h14a1 1 0 000-2H3zM3 10a1 1 0 000 2h8a1 1 0 000-2H3zM3 16a1 1 0 000 2h5a1 1 0 000-2H3z" />
          </svg>
        </span>
        <div>
          <h1 class="text-lg font-bold text-gray-900 leading-none">Component Library</h1>
          <p class="text-xs text-gray-400 mt-0.5">DotNetObd Dashboard UI Kit</p>
        </div>

        <!-- Colour swatches -->
        <div class="ml-auto flex items-center gap-2">
          <span class="w-5 h-5 rounded-full bg-brand-dark ring-2 ring-white shadow-sm" title="#1F6F5F" />
          <span class="w-5 h-5 rounded-full bg-brand ring-2 ring-white shadow-sm" title="#2FA084" />
          <span class="w-5 h-5 rounded-full bg-brand-light ring-2 ring-white shadow-sm" title="#6FCF97" />
          <span class="w-5 h-5 rounded-full bg-surface ring-2 ring-white shadow-sm border border-gray-200" title="#EEEEEE" />
        </div>
      </div>
    </header>

    <!-- ── Toast notification ───────────────────────────────────────────────── -->
    <Transition name="fade">
      <div
        v-if="toast"
        class="fixed bottom-6 right-6 z-[9999] bg-brand-dark text-white px-5 py-3 rounded-2xl shadow-xl text-sm font-medium"
      >
        {{ toast }}
      </div>
    </Transition>

    <main class="max-w-6xl mx-auto px-6 py-12 space-y-16">

      <!-- ════════════════════════════════════════════════════════════════════ -->
      <!-- SECTION: AppButton                                                   -->
      <!-- ════════════════════════════════════════════════════════════════════ -->
      <section>
        <SectionHeading title="AppButton" tag="AppButton" />

        <!-- Variants -->
        <AppCard title="Variants" subtitle="primary · secondary · ghost · danger" class="mt-5">
          <div class="flex flex-wrap gap-3">
            <AppButton variant="primary"   @click="notify('Primary clicked!')">Primary</AppButton>
            <AppButton variant="secondary" @click="notify('Secondary clicked!')">Secondary</AppButton>
            <AppButton variant="ghost"     @click="notify('Ghost clicked!')">Ghost</AppButton>
            <AppButton variant="danger"    @click="notify('Danger clicked!')">Danger</AppButton>
          </div>
        </AppCard>

        <!-- Sizes -->
        <AppCard title="Sizes" subtitle="sm · md · lg" class="mt-4">
          <div class="flex flex-wrap items-center gap-3">
            <AppButton size="sm">Small</AppButton>
            <AppButton size="md">Medium</AppButton>
            <AppButton size="lg">Large</AppButton>
          </div>
        </AppCard>

        <!-- States -->
        <AppCard title="States" subtitle="loading · disabled · full-width" class="mt-4">
          <div class="flex flex-col gap-3">
            <div class="flex flex-wrap gap-3">
              <AppButton :loading="loadingBtn" @click="simulateLoad">
                {{ loadingBtn ? 'Loading…' : 'Click to Load' }}
              </AppButton>
              <AppButton disabled>Disabled</AppButton>
              <AppButton variant="secondary" disabled>Disabled Secondary</AppButton>
            </div>
            <AppButton full-width variant="primary">Full Width Button</AppButton>
          </div>
        </AppCard>

        <!-- With icons -->
        <AppCard title="With Icon Slots" subtitle="icon-left · icon-right" class="mt-4">
          <div class="flex flex-wrap gap-3">
            <AppButton variant="primary">
              <template #icon-left>
                <svg class="w-4 h-4" viewBox="0 0 20 20" fill="currentColor">
                  <path fill-rule="evenodd" d="M10 3a7 7 0 100 14A7 7 0 0010 3zm-1 8V7a1 1 0 112 0v4a1 1 0 01-2 0zm0 3a1 1 0 112 0 1 1 0 01-2 0z" clip-rule="evenodd" />
                </svg>
              </template>
              Info Action
            </AppButton>
            <AppButton variant="secondary">
              Export
              <template #icon-right>
                <svg class="w-4 h-4" viewBox="0 0 20 20" fill="currentColor">
                  <path fill-rule="evenodd" d="M3 17a1 1 0 011-1h12a1 1 0 010 2H4a1 1 0 01-1-1zm3.293-9.707a1 1 0 011.414 0L9 8.586V3a1 1 0 112 0v5.586l1.293-1.293a1 1 0 111.414 1.414l-3 3a1 1 0 01-1.414 0l-3-3a1 1 0 010-1.414z" clip-rule="evenodd" />
                </svg>
              </template>
            </AppButton>
          </div>
        </AppCard>

        <!-- Code snippet -->
        <CodeSnippet :code="buttonCode" class="mt-4" />
      </section>

      <!-- ════════════════════════════════════════════════════════════════════ -->
      <!-- SECTION: AppInput                                                    -->
      <!-- ════════════════════════════════════════════════════════════════════ -->
      <section>
        <SectionHeading title="AppInput" tag="AppInput" />

        <div class="grid sm:grid-cols-2 gap-4 mt-5">
          <AppCard title="Normal">
            <AppInput
              v-model="inputNormal"
              label="Username"
              placeholder="e.g. john_doe"
              hint="Used for your public profile"
            />
          </AppCard>

          <AppCard title="With Email Type">
            <AppInput
              v-model="inputEmail"
              type="email"
              label="Email address"
              placeholder="you@example.com"
              required
            />
          </AppCard>

          <AppCard title="Error State">
            <AppInput
              v-model="inputError"
              type="email"
              label="Email address"
              placeholder="you@example.com"
              error="Please enter a valid email address"
            />
          </AppCard>

          <AppCard title="Disabled State">
            <AppInput
              v-model="inputDisabled"
              label="Read-only field"
              disabled
            />
          </AppCard>
        </div>

        <!-- With prefix/suffix icons -->
        <AppCard title="With Prefix / Suffix Slots" class="mt-4">
          <div class="flex flex-col gap-4 max-w-sm">
            <AppInput v-model="inputNormal" label="Search" placeholder="Search vehicles…">
              <template #prefix>
                <svg class="w-4 h-4" viewBox="0 0 20 20" fill="currentColor">
                  <path fill-rule="evenodd" d="M9 3.5a5.5 5.5 0 100 11 5.5 5.5 0 000-11zM2 9a7 7 0 1112.452 4.391l3.328 3.329a.75.75 0 11-1.06 1.06l-3.329-3.328A7 7 0 012 9z" clip-rule="evenodd" />
                </svg>
              </template>
            </AppInput>
            <AppInput v-model="inputEmail" type="number" label="OBD Port" placeholder="35000">
              <template #suffix>
                <span class="text-xs font-medium text-gray-400">PORT</span>
              </template>
            </AppInput>
          </div>
        </AppCard>

        <CodeSnippet :code="inputCode" class="mt-4" />
      </section>

      <!-- ════════════════════════════════════════════════════════════════════ -->
      <!-- SECTION: AppCard                                                     -->
      <!-- ════════════════════════════════════════════════════════════════════ -->
      <section>
        <SectionHeading title="AppCard" tag="AppCard" />

        <div class="grid sm:grid-cols-3 gap-4 mt-5">
          <!-- Simple -->
          <AppCard title="Default Card" subtitle="With title & subtitle">
            <p class="text-sm text-gray-600">
              Clean container with soft shadow and large border radius.
              Perfect for grouping related content.
            </p>
          </AppCard>

          <!-- Hoverable -->
          <AppCard title="Hoverable Card" subtitle="hover to lift" hoverable>
            <p class="text-sm text-gray-600">
              Add <code class="bg-surface px-1 rounded text-brand-dark text-xs">:hoverable="true"</code>
              for a subtle lift effect on hover.
            </p>
          </AppCard>

          <!-- Bordered -->
          <AppCard title="Bordered Card" subtitle="border instead of shadow" bordered>
            <p class="text-sm text-gray-600">
              Replace the shadow with a thin border using
              <code class="bg-surface px-1 rounded text-brand-dark text-xs">:bordered="true"</code>.
            </p>
          </AppCard>
        </div>

        <!-- With actions + footer slots -->
        <AppCard title="Card with Actions & Footer" subtitle="Uses all named slots" class="mt-4">
          <template #actions>
            <AppButton size="sm" variant="ghost">
              <svg class="w-4 h-4" viewBox="0 0 20 20" fill="currentColor">
                <path d="M10 3a1.5 1.5 0 110 3 1.5 1.5 0 010-3zM10 8.5a1.5 1.5 0 110 3 1.5 1.5 0 010-3zM11.5 15.5a1.5 1.5 0 10-3 0 1.5 1.5 0 003 0z" />
              </svg>
            </AppButton>
          </template>

          <p class="text-sm text-gray-600">
            Use <code class="bg-surface px-1 rounded text-brand-dark text-xs">#actions</code> for top-right
            controls and <code class="bg-surface px-1 rounded text-brand-dark text-xs">#footer</code> for an
            action bar at the bottom.
          </p>

          <template #footer>
            <div class="flex justify-end gap-2">
              <AppButton variant="secondary" size="sm">Cancel</AppButton>
              <AppButton variant="primary"   size="sm">Save changes</AppButton>
            </div>
          </template>
        </AppCard>

        <!-- Padding variants -->
        <div class="grid sm:grid-cols-3 gap-4 mt-4">
          <AppCard padding="sm" bordered>
            <p class="text-xs text-gray-500 font-medium">padding="sm"</p>
            <p class="text-sm text-gray-700 mt-1">Compact variant, ideal for data tables or lists.</p>
          </AppCard>
          <AppCard padding="md" bordered>
            <p class="text-xs text-gray-500 font-medium">padding="md" (default)</p>
            <p class="text-sm text-gray-700 mt-1">Standard spacing for most card use cases.</p>
          </AppCard>
          <AppCard padding="lg" bordered>
            <p class="text-xs text-gray-500 font-medium">padding="lg"</p>
            <p class="text-sm text-gray-700 mt-1">Generous spacing for hero or featured sections.</p>
          </AppCard>
        </div>

        <CodeSnippet :code="cardCode" class="mt-4" />
      </section>

      <!-- ════════════════════════════════════════════════════════════════════ -->
      <!-- SECTION: AppModal                                                    -->
      <!-- ════════════════════════════════════════════════════════════════════ -->
      <section>
        <SectionHeading title="AppModal" tag="AppModal" />

        <AppCard title="Sizes & Variants" subtitle="sm · md · lg · with footer" class="mt-5">
          <div class="flex flex-wrap gap-3">
            <AppButton variant="secondary" size="sm" @click="modalSm = true">Small Modal</AppButton>
            <AppButton variant="secondary"            @click="modalMd = true">Medium Modal</AppButton>
            <AppButton variant="secondary" size="lg"  @click="modalLg = true">Large Modal</AppButton>
            <AppButton variant="danger"               @click="confirmModal = true">Confirm Dialog</AppButton>
          </div>
        </AppCard>

        <CodeSnippet :code="modalCode" class="mt-4" />
      </section>

      <!-- ════════════════════════════════════════════════════════════════════ -->
      <!-- SECTION: Design Tokens                                               -->
      <!-- ════════════════════════════════════════════════════════════════════ -->
      <section>
        <SectionHeading title="Design Tokens" tag="@theme in style.css" />

        <div class="grid sm:grid-cols-2 lg:grid-cols-4 gap-4 mt-5">
          <TokenCard label="brand-dark"  hex="#1F6F5F" bg="bg-brand-dark"  dark />
          <TokenCard label="brand"       hex="#2FA084" bg="bg-brand"       dark />
          <TokenCard label="brand-light" hex="#6FCF97" bg="bg-brand-light" />
          <TokenCard label="surface"     hex="#EEEEEE" bg="bg-surface"     />
        </div>

        <!-- Radius tokens -->
        <AppCard title="Border Radius Tokens" class="mt-4">
          <div class="flex flex-wrap gap-4 items-end">
            <div v-for="r in radii" :key="r.name" class="flex flex-col items-center gap-2">
              <div
                class="w-12 h-12 bg-brand/20 border border-brand/30"
                :style="{ borderRadius: r.value }"
              />
              <span class="text-xs text-gray-500">{{ r.name }}</span>
              <span class="text-xs text-gray-400">{{ r.value }}</span>
            </div>
          </div>
        </AppCard>
      </section>

    </main>

    <!-- ════════ Modals (rendered via Teleport) ══════════════════════════════ -->

    <!-- Small -->
    <AppModal v-model="modalSm" title="Small Modal" size="sm">
      <p class="text-sm text-gray-600">
        This is a small modal. Good for quick confirmations or brief messages.
      </p>
      <template #footer>
        <div class="flex justify-end">
          <AppButton size="sm" @click="modalSm = false">Got it</AppButton>
        </div>
      </template>
    </AppModal>

    <!-- Medium -->
    <AppModal v-model="modalMd" title="Edit OBD Settings" size="md">
      <div class="space-y-4">
        <AppInput v-model="inputNormal" label="Device name" placeholder="ELM327 USB" />
        <AppInput v-model="inputEmail" type="number" label="Baud rate" placeholder="115200" />
        <AppInput
          label="Serial port"
          model-value="/dev/ttyUSB0"
          hint="Check dmesg or /dev/serial for available ports"
        />
      </div>
      <template #footer>
        <div class="flex justify-end gap-2">
          <AppButton variant="secondary" @click="modalMd = false">Cancel</AppButton>
          <AppButton @click="notify('Settings saved!'); modalMd = false">Save settings</AppButton>
        </div>
      </template>
    </AppModal>

    <!-- Large -->
    <AppModal v-model="modalLg" title="PID Schedule Overview" size="lg">
      <p class="text-sm text-gray-500 mb-4">
        A large modal is ideal for data-heavy flows like PID lists, logs, or wizards.
      </p>
      <div class="space-y-2">
        <div
          v-for="i in 6" :key="i"
          class="flex items-center justify-between px-4 py-3 rounded-xl bg-gray-50 border border-gray-100"
        >
          <div>
            <p class="text-sm font-medium text-gray-800">PID 0x{{ (i * 4).toString(16).padStart(2,'0').toUpperCase() }}</p>
            <p class="text-xs text-gray-400">Interval: {{ i * 200 }}ms</p>
          </div>
          <span class="text-xs px-2.5 py-1 rounded-full font-medium"
            :class="i % 2 === 0 ? 'bg-brand/10 text-brand-dark' : 'bg-gray-100 text-gray-500'">
            {{ i % 2 === 0 ? 'Active' : 'Paused' }}
          </span>
        </div>
      </div>
      <template #footer>
        <div class="flex justify-end">
          <AppButton variant="ghost" @click="modalLg = false">Close</AppButton>
        </div>
      </template>
    </AppModal>

    <!-- Confirm / Danger dialog -->
    <AppModal v-model="confirmModal" title="Delete connection profile?" size="sm">
      <p class="text-sm text-gray-600">
        This action cannot be undone. The profile and all associated schedule data will be permanently removed.
      </p>
      <template #footer>
        <div class="flex justify-end gap-2">
          <AppButton variant="secondary" size="sm" @click="confirmModal = false">Cancel</AppButton>
          <AppButton variant="danger" size="sm" @click="notify('Profile deleted!'); confirmModal = false">
            Yes, delete
          </AppButton>
        </div>
      </template>
    </AppModal>

  </div>
</template>

<!-- ── Inline sub-components (kept local to this view) ────────────────────── -->
<script>
// SectionHeading — title + tag badge
const SectionHeading = {
  props: ['title', 'tag'],
  template: `
    <div class="flex items-center gap-3 mb-1">
      <h2 class="text-2xl font-bold text-gray-900">{{ title }}</h2>
      <code class="text-xs px-2 py-0.5 bg-brand/10 text-brand-dark rounded-lg font-mono">
        &lt;{{ tag }} /&gt;
      </code>
    </div>
    <hr class="border-gray-200 mt-3" />
  `,
}

// TokenCard — colour swatch
const TokenCard = {
  props: ['label', 'hex', 'bg', 'dark'],
  template: `
    <div class="rounded-2xl overflow-hidden border border-gray-100 shadow-sm">
      <div :class="['h-20 w-full', bg]" />
      <div class="px-3 py-2 bg-white">
        <p class="text-sm font-semibold text-gray-800">{{ label }}</p>
        <p class="text-xs text-gray-400 font-mono">{{ hex }}</p>
      </div>
    </div>
  `,
}

// CodeSnippet — syntax-highlighted code block (basic)
const CodeSnippet = {
  props: ['code'],
  template: `
    <div class="rounded-2xl bg-gray-900 overflow-hidden">
      <div class="flex items-center justify-between px-4 py-2 border-b border-white/10">
        <span class="text-xs text-gray-400 font-mono">Example usage</span>
        <div class="flex gap-1.5">
          <span class="w-2.5 h-2.5 rounded-full bg-red-400/60" />
          <span class="w-2.5 h-2.5 rounded-full bg-yellow-400/60" />
          <span class="w-2.5 h-2.5 rounded-full bg-green-400/60" />
        </div>
      </div>
      <pre class="px-5 py-4 text-xs text-gray-300 font-mono leading-relaxed overflow-x-auto whitespace-pre">{{ code }}</pre>
    </div>
  `,
}

export default {
  components: { SectionHeading, TokenCard, CodeSnippet },
}
</script>



