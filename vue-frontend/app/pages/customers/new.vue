<script setup lang="ts">
import { ApiResponseCode, type CustomerEditDto } from '~/api-client';
import type { FormActions } from "~/lib/types";
import { makePageTitle, mapFormErrors } from "~/lib/utils";

definePageMeta({ layout: 'logged-in' });
useHead({
    title: makePageTitle("New Customer"),
});

const api = useApi().customers;
const toast = useToast();
const l = useLoading();
l.setLoading();

const initialValues: CustomerEditDto = {
    id: null,
    name: '',
    address: '',
    email: '',
    phone: '',
};

const onDestroy = async () => { await navigateTo('/customers'); }

const onSubmit = async (values: CustomerEditDto, actions: FormActions) => {
    const dto: CustomerEditDto = { ...values };
    const { data } = await api.createCustomer(dto);
    if (data.code != ApiResponseCode.Ok) {
        toast.add({
            title: 'Save Failed',
            description: data.message?.toString(),
            color: 'error',
            close: true,
        });

        if (data.formErrors) {
            actions.setErrors(mapFormErrors(data.formErrors));
        }
        return false;
    }
    toast.add({ title: 'Customer Created Successfully', color: 'success' });
    await navigateTo(`/customers/${data.data?.id}`);
    return true;
};
l.setIdle();
</script>

<template>
    <div class="h-full">
        <LoadingSpinner v-if="l.isLoading()" />
        <CustomerForm v-else :initial-values="initialValues" :on-submit="onSubmit" :on-destroy="onDestroy"
            :new-entity="true" />
    </div>
</template>
