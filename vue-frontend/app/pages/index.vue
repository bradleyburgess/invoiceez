<script setup lang="ts">
import { InvoicePaymentStatus, type InvoiceSummaryDto } from "~/api-client";
import PaidBadge from "~/components/PaidBadge.vue";
import UnpaidBadge from "~/components/UnpaidBadge.vue";
definePageMeta({
    layout: 'logged-in',
});

const api = useApi();
const l = useLoading();
const c = useCurrency();

l.setLoading();

const invoicesPromise = api.invoices.getUserInvoices();
const businessesPromise = api.businesses.getBusinesses();

const [invoicesResponse, businessesResponse] = await Promise.all([invoicesPromise, businessesPromise]);
const invoices = (invoicesResponse.data?.data?.invoices)?.sort(sortInvoiceSummariesByModified).slice(0, 5);
const businesses = businessesResponse.data?.data?.businesses;

const numBusinesses = businesses?.length || 0;
const numInvoices = invoices?.length || 0;

const getInvoiceBadge = (invoice: InvoiceSummaryDto): Component | null =>
    invoice.paymentStatus == InvoicePaymentStatus.Paid ? PaidBadge : UnpaidBadge;

l.setIdle();
</script>

<template>
    <LoadingSpinner v-if="l.isLoading()" />
    <AppContainer v-else>
        <SpacedColumn>
            <PageTitle>Dashboard</PageTitle>
            <div class="flex flex-wrap justify-center items-start gap-12">
                <UCard class="w-full max-w-md">
                    <template #header>
                        <h2 class="text-lg font-semibold">Your Businesses</h2>
                    </template>
                    <div v-if="numBusinesses > 0" class="space-y-1">
                        <DashboardItem v-for="business in businesses" :key="business.id"
                            :title="business.name ?? ''" :link="`/businesses/${business.id}`">
                            <template #description>{{ business.email }}</template>
                        </DashboardItem>
                    </div>
                    <p v-else>You do not have any businesses yet.</p>
                    <template #footer>
                        <UFieldGroup class="w-full">
                            <UButton v-if="numBusinesses > 0" color="neutral" variant="outline" class="flex-1 justify-center"
                                to="/businesses">
                                <UIcon name="i-lucide-clipboard-list" />
                                Manage Businesses
                            </UButton>
                            <UButton color="neutral" variant="outline" class="flex-1 justify-center" to="/businesses/new">
                                <UIcon name="i-lucide-plus" />
                                Add Business
                            </UButton>
                        </UFieldGroup>
                    </template>
                </UCard>
                <UCard class="w-full max-w-md">
                    <template #header>
                        <h2 class="text-lg font-semibold">Your Recent Invoices</h2>
                    </template>
                    <div v-if="numInvoices > 0" class="space-y-1">
                        <DashboardItem v-for="invoice in invoices" :key="invoice.id"
                            :title="`${invoice.invoiceNumber}`" :link="`/invoices/${invoice.id}`"
                            :badge="getInvoiceBadge(invoice)">
                            <template #description>
                                {{ invoice.customerName }}
                                <InlineSeparator />
                                {{ dateString(invoice.invoiceDate) }}
                                <InlineSeparator />
                                {{ c.format(invoice.totalAmount ?? 0, invoice.currency) }}
                            </template>
                        </DashboardItem>
                    </div>
                    <p v-else>You do not have any invoices yet.</p>
                    <template #footer>
                        <UFieldGroup class="w-full">
                            <UButton v-if="numInvoices > 0" color="neutral" variant="outline" class="flex-1 justify-center"
                                to="/invoices">
                                <UIcon name="i-lucide-clipboard-list" />
                                Manage Invoices
                            </UButton>
                            <UButton color="neutral" variant="outline" class="flex-1 justify-center" to="/invoices/new">
                                <UIcon name="i-lucide-plus" />
                                Add Invoice
                            </UButton>
                        </UFieldGroup>
                    </template>
                </UCard>
            </div>
        </SpacedColumn>
    </AppContainer>
</template>
