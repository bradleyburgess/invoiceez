<script setup lang="ts">
import type { FunctionalComponent } from "vue";
const { link, title, badge = null } = defineProps<{
    title: string,
    link: string,
    badge?: Component | FunctionalComponent | null,
}>();
</script>
<template>
    <div class="flex items-center gap-3 rounded-md p-3 transition-colors hover:bg-elevated cursor-pointer" @click="() => navigateTo(link)">
        <div class="min-w-0 flex-1">
            <div class="flex items-center gap-2 text-sm font-medium">
                <NuxtLink :to="link" class="hover:underline" @click.stop>
                    {{ title }}
                </NuxtLink>
                <component :is="badge" v-if="badge" />
            </div>
            <div class="text-sm text-muted">
                <slot name="description" />
            </div>
        </div>
        <UIcon name="i-lucide-chevron-right" class="size-5 text-muted" />
    </div>
</template>
