<script setup lang="ts">
import type { DetailItem } from "~/lib/types";
const { title, details, buttonIcon, buttonText, buttonLink } = defineProps<{
    title: string,
    details: DetailItem[],
    buttonIcon: string,
    buttonText: string,
    buttonLink: string,
}>();
</script>
<template>
    <UCard class="w-full max-w-sm">
        <template #header>
            <h3 class="font-semibold text-highlighted">{{ title }}</h3>
        </template>
        <div class="grid grid-cols-[7rem_1fr]">
            <template v-for="item in details" :key="`${title}-${item.heading}-${item.content}`">
                <SmallHeading>{{ item.heading }}</SmallHeading>
                <p v-if="typeof item.content == 'string'">{{ item.content }}</p>
                <component :is="item.content" v-else />
            </template>
        </div>
        <template #footer>
            <UButton :to="buttonLink" color="neutral" variant="outline" block>
                <UIcon :name="buttonIcon" /> <span>{{ buttonText }}</span>
            </UButton>
        </template>
    </UCard>
</template>
