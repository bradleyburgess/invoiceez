<script setup lang="ts">
import { Field, useForm } from 'vee-validate'
import { toTypedSchema } from '@vee-validate/zod'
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

const formSchema = toTypedSchema(z.object({
    email: schemas.emailSchema,
    password: schemas.strongPasswordSchema,
    confirmPassword: schemas.passwordSchema,
    firstName: schemas.nameSchema,
    lastName: schemas.nameSchema,
}).refine((data) => data.password === data.confirmPassword, {
    message: "Passwords do not match",
    path: ["confirmPassword"],
}));

const form = useForm({
    validationSchema: formSchema,
});

const registerLoading = ref<boolean>(false);
const registerDisabled = ref<boolean>(false);

const onSubmit = form.handleSubmit(async (values) => {
    registerLoading.value = true;
    registerDisabled.value = true;
    const response = await auth.register({
        email: values.email,
        password: values.password,
        confirmPassword: values.confirmPassword,
        firstName: values.firstName,
        lastName: values.lastName,
    });
    registerLoading.value = false;
    if (auth.isLoggedIn()) {
        return navigateTo('/');
    }
    if (response && response.code !== ApiResponseCode.Ok) {
        toast.add({
            title: 'Registration failed',
            description: response.message?.toString(),
            color: 'error',
            close: true,
            'onUpdate:open': (open: boolean) => {
                if (!open) registerDisabled.value = false;
            },
        });
    }
});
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
            <form class="space-y-6" @submit.prevent="onSubmit">
                <Field v-slot="{ field, errorMessage }" name="email">
                    <UFormField label="Email" :error="errorMessage">
                        <UInput v-bind="field" placeholder="Enter your email" class="w-full" />
                    </UFormField>
                </Field>
                <Field v-slot="{ field, errorMessage }" name="password">
                    <UFormField label="Password" :error="errorMessage">
                        <UInput v-bind="field" type="password" placeholder="Enter your password" class="w-full" />
                    </UFormField>
                </Field>
                <Field v-slot="{ field, errorMessage }" name="confirmPassword">
                    <UFormField label="Confirm Password" :error="errorMessage">
                        <UInput v-bind="field" type="password" placeholder="Enter your password again"
                            class="w-full" />
                    </UFormField>
                </Field>
                <Field v-slot="{ field, errorMessage }" name="firstName">
                    <UFormField label="First Name" :error="errorMessage">
                        <UInput v-bind="field" placeholder="Enter your first name" class="w-full" />
                    </UFormField>
                </Field>
                <Field v-slot="{ field, errorMessage }" name="lastName">
                    <UFormField label="Last Name" :error="errorMessage">
                        <UInput v-bind="field" placeholder="Enter your last name" class="w-full" />
                    </UFormField>
                </Field>
                <UButton type="submit" block :disabled="registerDisabled || registerLoading" :loading="registerLoading">
                    <UIcon v-if="!registerLoading" name="i-lucide-circle-arrow-right" />
                    Register
                </UButton>
                <p class="text-center text-sm text-muted">
                    Already have an account?
                    <NuxtLink class="text-primary hover:underline" to="/auth/login">Login</NuxtLink>
                </p>
            </form>
        </UCard>
    </div>
</template>
