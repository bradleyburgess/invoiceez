<script setup lang="ts">
import { ApiResponseCode, type CustomerEditDto } from '~/api-client';
import type { FormActions } from "~/lib/types";
import { makePageTitle, mapFormErrors } from "~/lib/utils";

definePageMeta({ layout: 'logged-in' });

const route = useRoute();
const api = useApi().customers;
const toast = useToast();
const l = useLoading();
l.setLoading();

const id = route.params.id as string;

const { data: customerData } = await useAsyncData(`customer-${id}`, async () => {
    const customerResponse = await api.getCustomer(id);
    if (customerResponse.data.code == ApiResponseCode.NotFound) {
        throw createError({ statusCode: 404, statusMessage: "Customer not found" });
    }
    if (customerResponse.data.code == ApiResponseCode.Unauthorized) {
        throw createError({ statusCode: 403, statusMessage: "You do not have access to this customer" });
    }
    const customer = customerResponse.data?.data;
    if (!customer) {
        throw createError({ statusCode: 404, statusMessage: "Customer not found" });
    }
    return customer;
});

useHead({
    title: makePageTitle(customerData?.value?.name ?? "View Customer"),
});

const initialValues = ref<CustomerEditDto>({
    id: customerData?.value?.id,
    name: customerData?.value?.name ?? '',
    address: customerData?.value?.address ?? '',
    email: customerData?.value?.email ?? '',
    phone: customerData?.value?.phone ?? '',
});

const onDestroy = async () => {
    l.setLoading();
    const { data } = await api.deleteCustomer(id);
    if (data.code != ApiResponseCode.Ok) {
        toast.add({
            title: 'Delete Failed',
            description: data.message?.toString(),
            color: 'error',
            close: true,
        });
        l.setIdle();
        return;
    }
    toast.add({ title: 'Customer Deleted Successfully', color: 'success' });
    await navigateTo('/customers');
};

const onSubmit = async (values: CustomerEditDto, actions: FormActions) => {
    const dto: CustomerEditDto = { ...initialValues.value, ...values, id };
    const { data } = await api.updateCustomer(id, dto);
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
    initialValues.value = {
        id: data.data?.id,
        name: data.data?.name ?? '',
        address: data.data?.address ?? '',
        email: data.data?.email ?? '',
        phone: data.data?.phone ?? '',
    };
    toast.add({ title: 'Customer Updated Successfully', color: 'success' });
    return true;
};
l.setIdle();
</script>

<template>
    <div class="h-full">
        <LoadingSpinner v-if="l.isLoading()" />
        <CustomerForm v-else :initial-values="initialValues" :on-submit="onSubmit" :on-destroy="onDestroy"
            :new-entity="false" />
    </div>
</template>
