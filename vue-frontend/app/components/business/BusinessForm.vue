<script setup lang="ts">
import * as z from "zod";
import { toTypedSchema } from '@vee-validate/zod';
import { Field, Form } from 'vee-validate'
import type { SubmissionHandler } from 'vee-validate'
import { emailSchema } from "~/lib/schemas";
import type { BusinessEditDto } from "~/api-client";

const formSchema = toTypedSchema(z.object({
    name: z.string().min(1, "Required").max(128, "Name must be less than 128 characters"),
    tagline: z.string().nullish(),
    address: z.string().max(512, "Address must be less than 512 characters"),
    email: emailSchema,
    phone: z.string().max(32, "Phone must be less than 32 characters"),
    website: z.string().max(128, "Website must be less than 128 characters").nullish(),
    defaultCurrency: z.enum(["USD", "EUR", "ZAR"]),
    defaultPaymentInstructions: z.string().nullish(),
}));

const currencyItems = Currencies.map((currency) => ({
    label: `${currency.code} - ${currency.display}`,
    value: currency.code,
}));

const { onSubmit, onDestroy, initialValues, newEntity } = defineProps<{
    onSubmit: SubmissionHandler,
    onDestroy: () => Promise<void>,
    initialValues: BusinessEditDto,
    newEntity: boolean
}>();

const editMode = ref<boolean>(newEntity ? true : false);
const isSubmitting = ref<boolean>(false);

const handleSubmit: SubmissionHandler = async (values, actions) => {
    isSubmitting.value = true;
    try {
        const result = await onSubmit(values, actions);
        if (!newEntity && result !== false) {
            editMode.value = false;
        }
    } finally {
        isSubmitting.value = false;
    }
};
</script>

<template>
    <Form v-slot="{ resetForm }" class="h-full flex items-center justify-center" :initial-values="initialValues"
        :validation-schema="formSchema" @submit="handleSubmit">
        <UCard class="w-full max-w-md mx-auto">
            <template #header>
                <div class="flex justify-between items-center gap-2">
                    <h2 class="font-semibold text-highlighted">
                        <span v-if="newEntity">New Business</span>
                        <span v-if="editMode && !newEntity">Edit </span>
                        <span v-if="!newEntity">{{ initialValues.name }}</span>
                    </h2>
                    <div class="flex gap-2">
                        <ConfirmDialog :title="`${getDestructiveWord(newEntity, true)} Business`"
                            :description="`Are you sure you want to ${getDestructiveWord(newEntity)} this business?`"
                            :confirm-label="getDestructiveWord(newEntity, true)" @confirm="onDestroy()">
                            <UButton type="button" color="neutral" variant="outline" square
                                :aria-label="`${getDestructiveWord(newEntity, true)} Business`">
                                <UIcon name="i-lucide-trash-2" />
                            </UButton>
                        </ConfirmDialog>
                        <UButton v-if="editMode && !newEntity" type="button" color="neutral" variant="outline" square
                            aria-label="Cancel Edit"
                            @click="() => { resetForm({ values: initialValues }); editMode = false }">
                            <UIcon name="i-lucide-undo" />
                        </UButton>
                        <UButton v-if="!newEntity && !editMode" type="button" color="neutral" variant="outline" square
                            aria-label="Edit Business" @click="editMode = true">
                            <UIcon name="i-lucide-pencil" />
                        </UButton>
                    </div>
                </div>
            </template>

            <div class="space-y-5">
                <Field v-slot="{ field, errorMessage }" name="name">
                    <UFormField label="Name" :error="errorMessage">
                        <UInput v-bind="field" placeholder="Enter your business name" :disabled="!editMode"
                            class="w-full" />
                    </UFormField>
                </Field>

                <Field v-slot="{ field, errorMessage }" name="tagline">
                    <UFormField label="Tagline" :error="errorMessage" help="Optional">
                        <UInput v-bind="field" placeholder="Enter your business tagline" :disabled="!editMode"
                            class="w-full" />
                    </UFormField>
                </Field>

                <Field v-slot="{ componentField, errorMessage }" name="defaultCurrency">
                    <UFormField label="Default Currency" :error="errorMessage">
                        <USelect v-bind="componentField" :items="currencyItems" :disabled="!editMode"
                            placeholder="Select a default currency for the business" class="w-full" />
                    </UFormField>
                </Field>

                <Field v-slot="{ field, errorMessage }" name="address">
                    <UFormField label="Address" :error="errorMessage">
                        <UTextarea v-bind="field" class="w-full" placeholder="Enter your business address"
                            :disabled="!editMode" />
                    </UFormField>
                </Field>

                <Field v-slot="{ field, errorMessage }" name="email">
                    <UFormField label="Email" :error="errorMessage">
                        <UInput v-bind="field" placeholder="Enter your business email" :disabled="!editMode"
                            class="w-full" />
                    </UFormField>
                </Field>

                <Field v-slot="{ field, errorMessage }" name="phone">
                    <UFormField label="Phone" :error="errorMessage">
                        <UInput v-bind="field" placeholder="Enter your business phone" :disabled="!editMode"
                            class="w-full" />
                    </UFormField>
                </Field>

                <Field v-slot="{ field, errorMessage }" name="website">
                    <UFormField label="Website" :error="errorMessage">
                        <UInput v-bind="field" placeholder="Enter your business website" :disabled="!editMode"
                            class="w-full" />
                    </UFormField>
                </Field>

                <Field v-slot="{ field, errorMessage }" name="defaultPaymentInstructions">
                    <UFormField label="Default Payment Instructions" :error="errorMessage"
                        help="You can include bank information, PayPal, etc.">
                        <UTextarea v-bind="field" class="w-full" placeholder="Enter your default payment instructions"
                            :disabled="!editMode" />
                    </UFormField>
                </Field>

                <UButton v-if="editMode" type="submit" block :disabled="isSubmitting" :loading="isSubmitting">
                    <UIcon v-if="!isSubmitting" name="i-lucide-save" />
                    Save
                </UButton>
            </div>
        </UCard>
    </Form>
</template>
