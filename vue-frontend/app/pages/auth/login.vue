<script setup lang="ts">
import * as z from 'zod'
import { emailSchema, passwordSchema } from '~/lib/schemas'

definePageMeta({
    layout: 'centered',
});
useHead({
    title: "Login | Invoiceez",
});

const auth = useAuth();
if (auth.isLoggedIn()) {
    navigateTo('/');
}

const allowRegistration = useRegistrationAllowed();
const toast = useToast();

const formSchema = z.object({
    email: emailSchema,
    password: passwordSchema,
});

const state = reactive({
    email: '',
    password: '',
});
const isSubmitting = ref(false);

async function onSubmit(event: { data: { email: string; password: string } }) {
    isSubmitting.value = true;
    try {
        const response = await auth.login({
            email: event.data.email,
            password: event.data.password,
        });
        if (auth.isLoggedIn()) {
            await navigateTo('/');
            return;
        }
        toast.add({
            title: 'Login Failed',
            description: response.message?.toString(),
            color: 'error',
            close: true,
        });
    } catch (e) {
        toast.add({
            title: 'Login Failed',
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
                <h2 class="text-lg font-semibold">Login</h2>
                <p class="text-muted text-sm mt-1">Login to your Invoiceez account</p>
            </template>
            <UForm :state="state" :schema="formSchema" class="space-y-6" @submit="onSubmit">
                <UFormField label="Email" name="email">
                    <UInput v-model="state.email" autofocus placeholder="Enter your email" class="w-full" />
                </UFormField>
                <UFormField label="Password" name="password">
                    <UInput v-model="state.password" type="password" placeholder="Enter your password" class="w-full" />
                </UFormField>
                <UButton type="submit" block :disabled="isSubmitting" :loading="isSubmitting">
                    <UIcon v-if="!isSubmitting" name="i-lucide-circle-arrow-right" />
                    Login
                </UButton>
                <p v-if="allowRegistration" class="text-center text-sm text-muted">
                    Don't have an account?
                    <NuxtLink to="/auth/register" class="text-primary hover:underline">Register</NuxtLink>
                </p>
            </UForm>
        </UCard>
    </div>
</template>
