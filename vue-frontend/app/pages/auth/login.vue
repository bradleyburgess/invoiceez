<script setup lang="ts">
import { Field, useForm } from 'vee-validate'
import { toTypedSchema } from '@vee-validate/zod'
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
const l = useLoading();

const formSchema = toTypedSchema(z.object({
    email: emailSchema,
    password: passwordSchema,
}));

const form = useForm({
    validationSchema: formSchema,
});

const onSubmit = form.handleSubmit(async (values) => {
    l.setLoading();
    try {
        const response = await auth.login({ email: values.email, password: values.password });
        if (auth.isLoggedIn()) {
            return navigateTo('/');
        }
        toast.add({
            title: 'Login Failed',
            description: response.message?.toString(),
            color: 'error',
            close: true,
            'onUpdate:open': (open: boolean) => {
                if (!open) l.setIdle();
            },
        });
    } catch (e) {
        toast.add({
            title: 'Login Failed',
            description: (e as Error)?.message?.toString(),
            color: 'error',
            close: true,
            'onUpdate:open': (open: boolean) => {
                if (!open) l.setIdle();
            },
        });
    }
    l.setIdle();
});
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
            <form class="space-y-6" @submit.prevent="onSubmit">
                <Field v-slot="{ field, errorMessage }" name="email">
                    <UFormField label="Email" :error="errorMessage">
                        <UInput v-bind="field" autofocus placeholder="Enter your email" class="w-full" />
                    </UFormField>
                </Field>
                <Field v-slot="{ field, errorMessage }" name="password">
                    <UFormField label="Password" :error="errorMessage">
                        <UInput v-bind="field" type="password" placeholder="Enter your password" class="w-full" />
                    </UFormField>
                </Field>
                <UButton type="submit" block :disabled="l.isLoading()" :loading="l.isLoading()">
                    <UIcon v-if="!l.isLoading()" name="i-lucide-circle-arrow-right" />
                    Login
                </UButton>
                <p v-if="allowRegistration" class="text-center text-sm text-muted">
                    Don't have an account?
                    <NuxtLink class="text-primary hover:underline" to="/auth/register">Register</NuxtLink>
                </p>
            </form>
        </UCard>
    </div>
</template>
