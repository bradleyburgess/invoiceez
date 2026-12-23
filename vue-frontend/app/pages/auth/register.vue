<script setup lang="ts">
import * as z from 'zod'
import * as schemas from '~/lib/schemas'
import { makePageTitle } from '~/lib/utils'
import { ApiResponseCode } from '~/api-client'

definePageMeta({
    layout: 'centered',
});
useHead({
    title: makePageTitle("Register"),
});

const auth = useAuth();
const allowRegistration = await auth.checkRegistrationAccepted();
if (!allowRegistration) navigateTo('/login');

const toast = useToast();

const formSchema = z.object({
    email: schemas.emailSchema,
    password: schemas.strongPasswordSchema,
    confirmPassword: schemas.passwordSchema,
    firstName: schemas.nameSchema,
    lastName: schemas.nameSchema,
}).refine((data) => data.password === data.confirmPassword, {
    message: "Passwords do not match",
    path: ["confirmPassword"],
});

const state = reactive({
    email: '',
    password: '',
    confirmPassword: '',
    firstName: '',
    lastName: '',
});
const isSubmitting = ref(false);

async function onSubmit(event: { data: z.infer<typeof formSchema> }) {
    isSubmitting.value = true;
    try {
        const response = await auth.register({
            email: event.data.email,
            password: event.data.password,
            confirmPassword: event.data.confirmPassword,
            firstName: event.data.firstName,
            lastName: event.data.lastName,
        });
        if (auth.isLoggedIn()) {
            await navigateTo('/');
            return;
        }
        if (response && response.code !== ApiResponseCode.Ok) {
            toast.add({
                title: 'Registration failed',
                description: response.message?.toString(),
                color: 'error',
                close: true,
            });
        }
    } catch (e) {
        toast.add({
            title: 'Registration failed',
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
    <div class="w-full max-w-sm p-2 space-y-8">
        <div class="px-16">
            <InvoiceezLogo />
        </div>
        <UCard>
            <template #header>
                <h2 class="text-lg font-semibold">Register</h2>
                <p class="text-muted text-sm mt-1">Create an Invoiceez account</p>
            </template>
            <UForm :state="state" :schema="formSchema" class="space-y-6" @submit="onSubmit">
                <UFormField label="Email" name="email">
                    <UInput v-model="state.email" placeholder="Enter your email" class="w-full" />
                </UFormField>
                <UFormField label="Password" name="password">
                    <UInput v-model="state.password" type="password" placeholder="Enter your password" class="w-full" />
                </UFormField>
                <UFormField label="Confirm Password" name="confirmPassword">
                    <UInput v-model="state.confirmPassword" type="password" placeholder="Enter your password again"
                        class="w-full" />
                </UFormField>
                <UFormField label="First Name" name="firstName">
                    <UInput v-model="state.firstName" placeholder="Enter your first name" class="w-full" />
                </UFormField>
                <UFormField label="Last Name" name="lastName">
                    <UInput v-model="state.lastName" placeholder="Enter your last name" class="w-full" />
                </UFormField>
                <UButton type="submit" block :disabled="isSubmitting" :loading="isSubmitting">
                    <UIcon v-if="!isSubmitting" name="i-lucide-circle-arrow-right" />
                    Register
                </UButton>
                <p class="text-center text-sm text-muted">
                    Already have an account?
                    <NuxtLink to="/auth/login" class="text-primary hover:underline">Login</NuxtLink>
                </p>
            </UForm>
        </UCard>
    </div>
</template>
