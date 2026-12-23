<script setup lang="ts">
import type { Row } from '@tanstack/vue-table';
import { ApiResponseCode, type CustomerDto } from '~/api-client';
import DataTable from '~/components/DataTable.vue';
import { customerTableColumns } from '~/components/customer/columns';
import { makePageTitle } from '~/lib/utils';

definePageMeta({ layout: 'logged-in' });
useHead({
    title: makePageTitle("Customers"),
});

const api = useApi().customers;
const l = useLoading();

l.setLoading();

const { data: response } = await api.getCustomers();
if (response.code != ApiResponseCode.Ok) {
    throw createError({ statusCode: 500, statusMessage: 'Failed to load customers' });
}
const customers = response.data ?? [];
l.setIdle();

function rowClickHandler(row: Row<CustomerDto>) {
    navigateTo(`/customers/${row.original.id}`);
}
</script>

<template>
    <LoadingSpinner v-if="l.isLoading()" />
    <AppContainer v-else>
        <SpacedColumn>
            <PageTitle>Your Customers</PageTitle>
            <div v-if="customers.length" class="max-w-6xl mx-auto">
                <DataTable :columns="customerTableColumns" :data="customers" :row-click-handler="rowClickHandler"
                    :show-new="true" new-link="/customers/new" />
            </div>
            <div v-else class="flex flex-col items-center">
                <p>You do not have any customers yet.</p>
                <EntityAddCard link="/customers/new" name="customer" />
            </div>
        </SpacedColumn>
    </AppContainer>
</template>
