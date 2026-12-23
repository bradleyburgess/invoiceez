<script setup lang="ts">
import * as z from 'zod'
import * as schemas from '~/lib/schemas'
import { makePageTitle, mapFormErrors } from '~/lib/utils'
import type { FormFieldError } from '~/lib/types'
import { ApiResponseCode } from '~/api-client'

definePageMeta({
    layout: 'logged-in',
});
useHead({
    title: makePageTitle("Account"),
});

const api = useApi().account;
const auth = useAuth();
const toast = useToast();

const formSchema = z.object({
    currentPassword: schemas.passwordSchema,
    newPassword: schemas.strongPasswordSchema,
    confirmNewPassword: schemas.passwordSchema,
}).refine((data) => data.newPassword === data.confirmNewPassword, {
    message: "Passwords do not match",
    path: ["confirmNewPassword"],
});

const state = reactive({
    currentPassword: '',
    newPassword: '',
    confirmNewPassword: '',
});
const formRef = ref<{
    setErrors: (errors: FormFieldError[]) => void;
    clear: (path?: string) => void;
} | null>(null);
const isSubmitting = ref(false);

async function onSubmit(event: { data: z.infer<typeof formSchema> }) {
    isSubmitting.value = true;
    formRef.value?.clear();
    try {
        const { data } = await api.changePassword({
            currentPassword: event.data.currentPassword,
            newPassword: event.data.newPassword,
            confirmNewPassword: event.data.confirmNewPassword,
        });
        if (data.code !== ApiResponseCode.Ok) {
            toast.add({
                title: 'Password Change Failed',
                description: data.message?.toString(),
                color: 'error',
                close: true,
            });
            if (data.formErrors) {
                formRef.value?.setErrors(mapFormErrors(data.formErrors));
            }
            return;
        }
        toast.add({
            title: 'Password Changed Successfully',
            description: 'Please log in again with your new password.',
            color: 'success',
            close: true,
        });
        await auth.logout();
    } catch (e) {
        toast.add({
            title: 'Password Change Failed',
            description: (e as Error)?.message?.toString(),
            color: 'error',
            close: true,
        });
    } finally {
        isSubmitting.value = false;
    }
}
</script>

<template>
    <div class="container mx-auto max-w-md">
        <UCard>
            <template #header>
                <h2 class="text-lg font-semibold">Account</h2>
                <p class="text-muted text-sm mt-1">Change your password</p>
            </template>
            <UForm ref="formRef" :state="state" :schema="formSchema" class="space-y-6" @submit="onSubmit">
                <UFormField label="Current Password" name="currentPassword">
                    <UInput v-model="state.currentPassword" type="password" autocomplete="current-password"
                        placeholder="Enter your current password" class="w-full" />
                </UFormField>
                <UFormField label="New Password" name="newPassword"
                    help="At least 12 characters, including uppercase, lowercase, number, and special character">
                    <UInput v-model="state.newPassword" type="password" autocomplete="new-password"
                        placeholder="Enter your new password" class="w-full" />
                </UFormField>
                <UFormField label="Confirm New Password" name="confirmNewPassword">
                    <UInput v-model="state.confirmNewPassword" type="password" autocomplete="new-password"
                        placeholder="Enter your new password again" class="w-full" />
                </UFormField>
                <UButton type="submit" block :disabled="isSubmitting" :loading="isSubmitting">
                    <UIcon v-if="!isSubmitting" name="i-lucide-save" />
                    Change Password
                </UButton>
            </UForm>
        </UCard>
    </div>
</template>
