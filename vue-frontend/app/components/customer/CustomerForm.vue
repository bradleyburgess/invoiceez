<script setup lang="ts">
import * as z from "zod";
import { emailSchema } from "~/lib/schemas";
import type { CustomerEditDto } from "~/api-client";
import type { FormActions, FormFieldError } from "~/lib/types";

const formSchema = z.object({
    name: z.string().min(1, "Required").max(128, "Name must be less than 128 characters"),
    address: z.string().min(1, "Required").max(512, "Address must be less than 512 characters"),
    email: emailSchema,
    phone: z.string().min(1, "Required").max(32, "Phone must be less than 32 characters"),
});

type CustomerFormValues = z.infer<typeof formSchema>;

const { onSubmit, onDestroy, initialValues, newEntity } = defineProps<{
    onSubmit: (values: CustomerEditDto, actions: FormActions) => unknown,
    onDestroy: () => Promise<void>,
    initialValues: CustomerEditDto,
    newEntity: boolean
}>();

function toFormValues(values: CustomerEditDto): CustomerFormValues {
    return {
        name: values.name ?? '',
        address: values.address ?? '',
        email: values.email ?? '',
        phone: values.phone ?? '',
    };
}

const formRef = ref<{
    setErrors: (errors: FormFieldError[]) => void;
    clear: (path?: string) => void;
} | null>(null);
const state = reactive<CustomerFormValues>(toFormValues(initialValues));
const editMode = ref<boolean>(newEntity ? true : false);
const isSubmitting = ref<boolean>(false);

watch(() => initialValues, (values) => {
    Object.assign(state, toFormValues(values));
    formRef.value?.clear();
}, { deep: true });

async function handleSubmit(event: { data: CustomerEditDto }) {
    isSubmitting.value = true;
    try {
        const result = await onSubmit(event.data, {
            setErrors: (errors) => formRef.value?.setErrors(errors),
        });
        if (!newEntity && result !== false) {
            editMode.value = false;
        }
    } finally {
        isSubmitting.value = false;
    }
}

function cancelEdit() {
    Object.assign(state, toFormValues(initialValues));
    formRef.value?.clear();
    editMode.value = false;
}
</script>

<template>
    <UForm ref="formRef" :state="state" :schema="formSchema" class="h-full flex items-center justify-center"
        @submit="handleSubmit">
        <UCard class="w-full max-w-md mx-auto">
            <template #header>
                <div class="flex justify-between items-center gap-2">
                    <h2 class="font-semibold text-highlighted">
                        <span v-if="newEntity">New Customer</span>
                        <span v-if="editMode && !newEntity">Edit </span>
                        <span v-if="!newEntity">{{ initialValues.name }}</span>
                    </h2>
                    <div class="flex gap-2">
                        <ConfirmDialog :title="`${getDestructiveWord(newEntity, true)} Customer`"
                            :description="`Are you sure you want to ${getDestructiveWord(newEntity)} this customer?`"
                            :confirm-label="getDestructiveWord(newEntity, true)" @confirm="onDestroy()">
                            <UButton type="button" color="neutral" variant="outline" square
                                :aria-label="`${getDestructiveWord(newEntity, true)} Customer`">
                                <UIcon name="i-lucide-trash-2" />
                            </UButton>
                        </ConfirmDialog>
                        <UButton v-if="editMode && !newEntity" type="button" color="neutral" variant="outline" square
                            aria-label="Cancel Edit" @click="cancelEdit">
                            <UIcon name="i-lucide-undo" />
                        </UButton>
                        <UButton v-if="!newEntity && !editMode" type="button" color="neutral" variant="outline" square
                            aria-label="Edit Customer" @click="editMode = true">
                            <UIcon name="i-lucide-pencil" />
                        </UButton>
                    </div>
                </div>
            </template>

            <div class="space-y-5">
                <UFormField label="Name" name="name">
                    <UInput v-model="state.name" placeholder="Enter customer name" :disabled="!editMode"
                        class="w-full" />
                </UFormField>

                <UFormField label="Address" name="address">
                    <UTextarea v-model="state.address" class="w-full" placeholder="Enter customer address"
                        :disabled="!editMode" />
                </UFormField>

                <UFormField label="Email" name="email">
                    <UInput v-model="state.email" placeholder="Enter customer email" :disabled="!editMode"
                        class="w-full" />
                </UFormField>

                <UFormField label="Phone" name="phone">
                    <UInput v-model="state.phone" placeholder="Enter customer phone" :disabled="!editMode"
                        class="w-full" />
                </UFormField>

                <UButton v-if="editMode" type="submit" block :disabled="isSubmitting" :loading="isSubmitting">
                    <UIcon v-if="!isSubmitting" name="i-lucide-save" />
                    Save
                </UButton>
            </div>
        </UCard>
    </UForm>
</template>
