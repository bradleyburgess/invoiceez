<script setup lang="ts">
const { name, link } = defineProps<{
    name: string,
    link: string,
}>();
</script>

<template>
    <div class="w-full max-w-sm flex justify-center items-center p-12">
        <NuxtLink :to="link">
            <div class="flex flex-col gap-2 items-center">
                <UButton color="neutral" variant="outline" square size="xl" class="rounded-full p-8 aspect-square">
                    <UIcon name="i-lucide-plus" class="size-8" />
                </UButton>
                <span class="text-xs text-muted">Add a {{ name }}</span>
            </div>
        </NuxtLink>
    </div>
</template>
