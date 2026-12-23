<script setup lang="ts">
const { title, description, confirmLabel } = defineProps<{
    title: string;
    description: string;
    confirmLabel: string;
}>();

const emit = defineEmits<{
    confirm: [];
}>();

const open = ref(false);

function confirm() {
    emit("confirm");
    open.value = false;
}
</script>

<template>
    <UModal v-model:open="open" :title="title" :description="description" :dismissible="false" :close="false">
        <slot />
        <template #footer>
            <UButton color="neutral" variant="outline" @click="open = false">Cancel</UButton>
            <UButton color="error" :label="confirmLabel" @click="confirm" />
        </template>
    </UModal>
</template>
