<script setup lang="ts">
import { CalendarDate, parseDate } from "@internationalized/date"
import * as z from "zod";
import { emailSchema, currencySchema, requiredStringSchema } from "~/lib/schemas";
import {
    CurrencyCode,
    InvoiceDiscountType,
    InvoicePaymentStatus,
    type BusinessDto,
    type CustomerDto,
    type InvoiceDiscountEditDto,
    type InvoiceEditDto,
    type InvoiceItemEditDto,
} from "~/api-client";
import { VueDraggable } from 'vue-draggable-plus';

const {
    businesses,
    customers,
    onSubmit,
    invoice,
    generateInvoiceNumber,
    validateInvoiceNumber,
} = defineProps<{
    onSubmit: (invoice: InvoiceEditDto) => unknown,
    invoice: InvoiceEditDto,
    businesses: BusinessDto[],
    customers: CustomerDto[],
    generateInvoiceNumber: (date: string) => Promise<string>,
    validateInvoiceNumber: (invoiceNumber: string, invoiceId?: string | null | undefined)
        => Promise<[boolean, string | null]>,
}>();

function makeCustomerDisplayText(customer: CustomerDto): string {
    const sb: string[] = [];
    sb.push(customer.name ?? "");
    if (customer.email) sb.push(`(${customer.email})`);
    return sb.join(" ");
}

const l = useLoading();
const c = useCurrency();
const api = useApi();
const toast = useToast();

const currencyItems = Currencies.map((currency) => ({
    label: `${currency.code} - ${currency.display}`,
    value: currency.code,
}));
const discountTypeItems = [InvoiceDiscountType.Fixed, InvoiceDiscountType.Percentage].map((type) => ({
    label: type,
    value: type,
}));
const businessItems = computed(() => [
    ...(businesses.length ? [{ type: "label" as const, label: "Saved Businesses" }] : []),
    ...businesses.map((business) => ({ label: business.name ?? "", value: business.id! })),
    { type: "separator" as const },
    { label: "New Business", value: BLANKUUID },
]);
type CustomerSelectItem = {
    label?: string
    value?: string
    type?: "label" | "separator"
}
const customerItems = computed<CustomerSelectItem[]>(() => [
    ...(customers.length ? [{ type: "label" as const, label: "Saved Customers" }] : []),
    ...customers.map((customer) => ({ label: makeCustomerDisplayText(customer), value: customer.id! })),
    { type: "separator" as const },
    { label: "New Customer", value: BLANKUUID },
]);


const isDownloading = ref<boolean>(false);

async function downloadInvoice() {
    isDownloading.value = true;
    const response = await api.invoices.generateInvoicePdf(invoice.id!, { responseType: 'blob' });
    const filename = `${businesses.find(b => b.id == invoice.businessId)?.name} - ${invoice.invoiceNumber}.pdf`;
    const blob = new Blob([response.data], { type: 'application/pdf ' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = filename;
    document.body.appendChild(a);
    a.click();
    a.remove();
    URL.revokeObjectURL(url);
    isDownloading.value = false;
}

function toFormValues(values: InvoiceEditDto): InvoiceFormValues {
    return {
        id: values.id ?? null,
        invoiceNumber: values.invoiceNumber ?? '',
        invoiceDate: values.invoiceDate ? values.invoiceDate.split("T")[0]! : '',
        currency: values.currency ?? CurrencyCode.Usd,
        paymentInstructions: values.paymentInstructions ?? '',
        customerId: values.customerId ?? undefined,
        customerName: values.customerName ?? '',
        customerPhone: values.customerPhone ?? '',
        customerEmail: values.customerEmail ?? '',
        customerAddress: values.customerAddress ?? '',
        businessId: values.businessId ?? undefined,
        shouldSaveCustomer: values.shouldSaveCustomer ?? false,
        businessName: values.businessName ?? '',
        businessTagline: values.businessTagline ?? '',
        businessEmail: values.businessEmail ?? '',
        businessPhone: values.businessPhone ?? '',
        businessAddress: values.businessAddress ?? '',
        businessWebsite: values.businessWebsite ?? '',
        shouldSaveBusiness: values.shouldSaveBusiness ?? !values.businessId,
        paymentStatus: values.paymentStatus ?? InvoicePaymentStatus.Unpaid,
    };
}

const initialValues = ref<InvoiceFormValues>(toFormValues(invoice));
const formRef = ref<{ clear: (path?: string) => void } | null>(null);
const state = reactive<InvoiceFormValues>(toFormValues(invoice));

watch(() => invoice, (newVal) => {
    const values = toFormValues(newVal);
    initialValues.value = values;
    Object.assign(state, values);
    formRef.value?.clear();
});

const newEntity = !invoice.id;
const editMode = ref<boolean>(newEntity);
const isSubmitting = ref<boolean>(false);

async function handleInvoiceSubmit(event: { data: InvoiceFormValues }) {
    const _values = event.data;
    const dto: InvoiceEditDto = { ..._values };
    dto.invoiceDate = new Date(dto.invoiceDate!).toISOString();
    dto.items = itemsRef.value.map((item, idx) => ({ ...item, order: idx }));
    dto.discounts = [...discountsRef.value];
    dto.shouldSaveCustomer = _values.shouldSaveCustomer ?? false;
    dto.shouldSaveBusiness = _values.shouldSaveBusiness ?? false;
    if (dto.customerId === BLANKUUID) dto.customerId = null;
    if (dto.businessId === BLANKUUID) dto.businessId = null;
    isSubmitting.value = true;
    try {
        const result = await onSubmit(dto);
        if (!newEntity && result !== false) {
            editMode.value = false;
        }
    } finally {
        isSubmitting.value = false;
    }
}

function cancelEdit() {
    Object.assign(state, toFormValues(initialValues.value));
    formRef.value?.clear();
    editMode.value = false;
}

function onBusinessChange(value: string | undefined) {
    if (value) {
        const business = businesses.find(b => b.id == value);
        state.businessId = value;
        state.currency = business?.defaultCurrency ?? state.currency;
        state.paymentInstructions = business?.defaultPaymentInstructions ?? '';
        state.businessName = business?.name ?? '';
        state.businessEmail = business?.email ?? '';
        state.businessPhone = business?.phone ?? '';
        state.businessAddress = business?.address ?? '';
        state.shouldSaveBusiness = !business;
        shouldUpdateBusinessCheckboxDisabled.value = !business;
    } else {
        state.businessId = undefined;
        state.shouldSaveBusiness = true;
        shouldUpdateBusinessCheckboxDisabled.value = true;
    }
}

function onCustomerChange(value: string | undefined) {
    if (value) {
        const customer = customers.find(c => c.id == value);
        state.customerId = value;
        state.customerName = customer?.name ?? '';
        state.customerEmail = customer?.email ?? '';
        state.customerPhone = customer?.phone ?? '';
        state.customerAddress = customer?.address ?? '';
    } else {
        state.customerId = undefined;
    }
}

async function duplicateInvoice() {
    l.setLoading();
    const { data } = await api.invoices.duplicateInvoice(invoice.id!);
    navigateTo(`/invoices/${data?.data?.id ?? ''}`);
}

const shouldUpdateBusinessCheckboxDisabled = ref<boolean>(!invoice.businessId);

// ====================================================================================================================
// Form Schemas =======================================================================================================
// ====================================================================================================================
const formSchema = z.object({
    id: z.string().uuid().nullish(),
    invoiceNumber: z.string().min(4, "Must be at least 4 characters").refine(async (val) => {
        const [isValid] = await validateInvoiceNumber(val, invoice.id);
        return isValid;
    }, { message: "An invoice with that number already exists" }),
    invoiceDate: requiredStringSchema,
    currency: z.enum([CurrencyCode.Usd, CurrencyCode.Eur, CurrencyCode.Zar]),
    paymentInstructions: requiredStringSchema,
    customerId: z.string().optional(),
    customerName: requiredStringSchema,
    customerPhone: requiredStringSchema,
    customerEmail: requiredStringSchema,
    customerAddress: requiredStringSchema,
    businessId: z.string().optional(),
    shouldSaveCustomer: z.boolean().optional(),
    businessName: requiredStringSchema,
    businessTagline: z.string(),
    businessEmail: emailSchema,
    businessPhone: requiredStringSchema,
    businessAddress: requiredStringSchema,
    businessWebsite: z.string(),
    shouldSaveBusiness: z.boolean().optional(),
    paymentStatus: z.enum(['Paid', 'Unpaid']),
});

type InvoiceFormValues = z.infer<typeof formSchema>;

const itemFormSchema = z.object({
    id: z.string().uuid().nullable(),
    description: z.string(),
    quantity: z.number().multipleOf(0.01).positive("Must be a positive number"),
    rate: currencySchema,
});

const discountFormSchema = z.object({
    id: z.string().uuid().nullable(),
    description: z.string(),
    amount: currencySchema,
    type: z.enum(['Fixed', 'Percentage']),
});

// ====================================================================================================================
// Calendar Component =================================================================================================
// ====================================================================================================================

const today = new Date();

const getMinCalendarValue = () => new CalendarDate(1900, 1, 1);
const getMaxCalendarValue = () => new CalendarDate(today.getFullYear() + 1, today.getMonth() + 1, today.getDate())

const datePlaceholder = ref()

async function onGenerate() {
    const result = await generateInvoiceNumber(state.invoiceDate)
    state.invoiceNumber = result;
    formRef.value?.clear('invoiceNumber');
}

// ====================================================================================================================
// Invoice Items ======================================================================================================
// ====================================================================================================================
const sortedInitialItems = [...(invoice.items ?? [])].sort((a, b) => (a.order ?? 0) - (b.order ?? 0));
const itemsRef = ref<InvoiceItemEditDto[]>(sortedInitialItems);

const itemDialogOpen = ref<boolean>(false);
const editItem = ref<InvoiceItemEditDto | null>(null);
const editItemIndex = ref<number | null>(null);
const itemFormState = reactive<Omit<InvoiceItemEditDto, 'description'> & { description: string }>({
    id: blankUuid(),
    description: '',
    quantity: undefined,
    rate: undefined,
    order: 0,
});

function openItemDialog(index: number | null) {
    if (index != null) {
        editItemIndex.value = index;
        editItem.value = { ...itemsRef.value[index]! };
    } else {
        editItem.value = { id: blankUuid(), description: '', quantity: undefined, rate: undefined, order: itemsRef.value.length };
    }
    Object.assign(itemFormState, editItem.value);
    itemDialogOpen.value = true;
}

function duplicateItem(idx: number) {
    const newItem = { ...itemsRef.value[idx] };
    newItem.id = null;
    newItem.description = newItem.description + " (copy)";
    itemsRef.value.push(newItem);
}

function removeItem(idx: number) {
    itemsRef.value = itemsRef.value.filter((it, i) => i != idx);
}

async function handleItemDialogSubmit(event: { data: InvoiceItemEditDto }) {
    const values = event.data;
    if (editItemIndex.value == null) {
        itemsRef.value.push({ ...values, order: itemsRef.value.length, invoiceId: invoice.id ?? blankUuid() });
    } else {
        itemsRef.value[editItemIndex.value] = {
            ...itemsRef.value[editItemIndex.value]!,
            ...values,
            invoiceId: invoice.id ?? blankUuid(),
        };
    }
    editItem.value = null;
    editItemIndex.value = null;
    itemDialogOpen.value = false;
}

function makeItemText(item: InvoiceItemEditDto) {
    return `${item.quantity ?? 0} @ ${c.format(item.rate ?? 0, state.currency)}`;
}

// ====================================================================================================================
// Invoice Discounts ==================================================================================================
// ====================================================================================================================
const discountsRef = ref<InvoiceDiscountEditDto[]>([...invoice.discounts ?? []]);

const discountDialogOpen = ref<boolean>(false);
const editDiscount = ref<InvoiceDiscountEditDto | null>(null);
const editDiscountIndex = ref<number | null>(null);
const discountFormState = reactive<Omit<InvoiceDiscountEditDto, 'description'> & { description: string }>({
    id: blankUuid(),
    description: '',
    amount: undefined,
    type: undefined,
});

function openDiscountDialog(index: number | null) {
    if (index != null) {
        editDiscountIndex.value = index;
        editDiscount.value = { ...discountsRef.value[index]! };
    } else {
        editDiscount.value = { id: blankUuid(), description: '', amount: undefined, type: undefined };
    }
    Object.assign(discountFormState, editDiscount.value);
    discountDialogOpen.value = true;
}

function duplicateDiscount(idx: number) {
    const newDiscount = { ...discountsRef.value[idx] };
    newDiscount.id = null;
    newDiscount.description = newDiscount.description + " (copy)";
    discountsRef.value.push(newDiscount);
}

function removeDiscount(idx: number) {
    discountsRef.value = discountsRef.value.filter((it, i) => i != idx);
}

async function handleDiscountDialogSubmit(event: { data: InvoiceDiscountEditDto }) {
    const values = event.data;
    if (editDiscountIndex.value == null) {
        discountsRef.value.push({ ...values, invoiceId: invoice.id ?? blankUuid() });
    } else {
        discountsRef.value[editDiscountIndex.value] = {
            ...discountsRef.value[editDiscountIndex.value]!,
            ...values,
            invoiceId: invoice.id ?? blankUuid(),
        };
    }
    editDiscount.value = null;
    editDiscountIndex.value = null;
    discountDialogOpen.value = false;
}

function makeDiscountText(discount: InvoiceDiscountEditDto) {
    if (discount.type == InvoiceDiscountType.Percentage)
        return `${discount.amount?.toFixed(2)}%`;
    return c.format(discount.amount ?? 0, state.currency);
}

async function deleteInvoice() {
    if (!newEntity) {
        await api.invoices.deleteInvoice(invoice.id!);
        toast.add({ title: 'Invoice deleted successfully', color: 'success' });
    }
    return navigateTo('/invoices');
}
</script>

<template>
    <UForm ref="formRef" :state="state" :schema="formSchema" class="h-full flex justify-center"
        @submit="handleInvoiceSubmit">
        <UCard class="w-full max-w-md lg:max-w-5xl mx-auto">
            <template #header>
                <div class="flex justify-between items-center gap-2">
                    <h2 class="font-semibold text-highlighted">
                        <span v-if="newEntity">New Invoice</span>
                        <span v-if="editMode && !newEntity">Edit </span>
                        <span v-if="!newEntity">{{ initialValues.invoiceNumber }}</span>
                    </h2>
                    <div class="flex gap-2">
                        <ConfirmDialog :title="`${getDestructiveWord(newEntity, true)} Invoice`"
                            :description="`Are you sure you want to ${getDestructiveWord(newEntity)} this invoice?`"
                            :confirm-label="getDestructiveWord(newEntity, true)" @confirm="deleteInvoice()">
                            <UButton type="button" color="neutral" variant="outline" square
                                :aria-label="`${getDestructiveWord(newEntity, true)} Invoice`">
                                <UIcon name="i-lucide-trash-2" />
                            </UButton>
                        </ConfirmDialog>
                        <UButton v-if="editMode" type="submit" color="neutral" variant="outline" square
                            aria-label="Save Invoice">
                            <UIcon name="i-lucide-save" />
                        </UButton>
                        <UButton v-if="editMode && !newEntity" type="button" color="neutral" variant="outline" square
                            aria-label="Cancel Edit" @click="cancelEdit">
                            <UIcon name="i-lucide-undo" />
                        </UButton>
                        <template v-if="!newEntity && !editMode">
                            <UButton type="button" color="neutral" variant="outline" square
                                aria-label="Duplicate Invoice" @click="duplicateInvoice()">
                                <UIcon name="i-lucide-copy" />
                            </UButton>
                            <UButton type="button" color="neutral" variant="outline" square
                                aria-label="Edit Invoice" @click="editMode = true">
                                <UIcon name="i-lucide-pencil" />
                            </UButton>
                        </template>
                    </div>
                </div>
            </template>

            <div class="space-y-5">
                <div class="grid grid-cols-1 gap-5 lg:grid-cols-2 lg:gap-8">
                    <div class="contents lg:block lg:space-y-5">
                        <div class="space-y-5 order-1">
                            <UFormField label="Business" name="businessId">
                                <USelect v-model="state.businessId" :items="businessItems" :disabled="!editMode"
                                    placeholder="Select the business of the invoice" class="w-full"
                                    @update:model-value="onBusinessChange" />
                            </UFormField>

                            <UFormField label="Business Name" name="businessName">
                                <UInput v-model="state.businessName" placeholder="Enter business name" :disabled="!editMode"
                                    class="w-full" />
                            </UFormField>

                            <UFormField label="Business Tagline" name="businessTagline">
                                <UInput v-model="state.businessTagline" placeholder="Enter business tagline" :disabled="!editMode"
                                    class="w-full" />
                            </UFormField>

                            <UFormField label="Business Email" name="businessEmail">
                                <UInput v-model="state.businessEmail" placeholder="Enter business email" :disabled="!editMode"
                                    class="w-full" />
                            </UFormField>

                            <UFormField label="Business Phone" name="businessPhone">
                                <UInput v-model="state.businessPhone" placeholder="Enter business phone" :disabled="!editMode"
                                    class="w-full" />
                            </UFormField>

                            <UFormField label="Business Website" name="businessWebsite">
                                <UInput v-model="state.businessWebsite" placeholder="Enter business website" :disabled="!editMode"
                                    class="w-full" />
                            </UFormField>

                            <UFormField label="Business Address" name="businessAddress">
                                <UTextarea v-model="state.businessAddress" class="w-full" :ui="{ base: 'resize-none' }"
                                    placeholder="Enter business address" :disabled="!editMode" />
                            </UFormField>

                            <UFormField v-if="editMode" name="shouldSaveBusiness">
                                <UCheckbox :model-value="Boolean(state.shouldSaveBusiness)"
                                    :disabled="!editMode || shouldUpdateBusinessCheckboxDisabled"
                                    @update:model-value="(value) => { state.shouldSaveBusiness = Boolean(value) }">
                                    <template #label>
                                        <span :class="{ 'text-muted': shouldUpdateBusinessCheckboxDisabled }">Save Business</span>
                                    </template>
                                    <template #description>
                                        This will create new business or update an existing business with new details.
                                    </template>
                                </UCheckbox>
                            </UFormField>

                            <UFormField label="Currency" name="currency">
                                <USelect v-model="state.currency" :items="currencyItems" :disabled="!editMode"
                                    placeholder="Select a currency for the invoice" class="w-full" />
                            </UFormField>
                        </div>

                        <div class="space-y-5 order-4">
                            <UFormField label="Payment Instructions" name="paymentInstructions">
                                <UTextarea v-model="state.paymentInstructions" class="w-full" :ui="{ base: 'resize-none' }"
                                    placeholder="Enter payment instructions" :disabled="!editMode" />
                            </UFormField>
                        </div>
                    </div>

                    <div class="contents lg:block lg:space-y-5">
                        <div class="space-y-5 order-2">
                            <div class="flex justify-between gap-4">
                                <UFormField label="Invoice Date" name="invoiceDate">
                                    <UPopover>
                                        <UButton type="button" color="neutral" variant="outline" :disabled="!editMode"
                                            class="w-[240px] justify-start">
                                            {{ displayDate(state.invoiceDate) }}
                                            <UIcon name="i-lucide-calendar" class="ms-auto size-4" />
                                        </UButton>
                                        <template #content>
                                            <UCalendar v-model:placeholder="datePlaceholder" :min-value="getMinCalendarValue()"
                                                :max-value="getMaxCalendarValue()"
                                                :model-value="state.invoiceDate ? parseDate(state.invoiceDate) : undefined"
                                                calendar-label="Invoice date" initial-focus :week-starts-on="1"
                                                :prevent-deselect="true"
                                                @update:model-value="(value) => { state.invoiceDate = value ? value.toString() : '' }" />
                                        </template>
                                    </UPopover>
                                </UFormField>

                                <UFormField v-if="!newEntity" label="Paid" name="paymentStatus">
                                    <USwitch :disabled="!editMode"
                                        :model-value="state.paymentStatus === InvoicePaymentStatus.Paid"
                                        @update:model-value="(value) => { state.paymentStatus = value ? InvoicePaymentStatus.Paid : InvoicePaymentStatus.Unpaid }" />
                                </UFormField>
                            </div>
                        </div>

                        <div class="space-y-5 order-3">
                            <UFormField label="Invoice Number" name="invoiceNumber">
                                <div class="flex gap-4 items-start">
                                    <UInput v-model="state.invoiceNumber" placeholder="Enter the invoice number" :disabled="!editMode"
                                        class="flex-1" />
                                    <UButton v-if="editMode" type="button" @click="onGenerate">
                                        <UIcon name="i-lucide-refresh-cw" />
                                        Generate
                                    </UButton>
                                </div>
                            </UFormField>
                        </div>

                        <USeparator class="hidden lg:block" />

                        <div class="space-y-5 order-6">
                            <UFormField label="Customer" name="customerId">
                                <USelectMenu v-model="state.customerId" :items="customerItems" value-key="value"
                                    :search-input="{ placeholder: 'Search customers...' }" :disabled="!editMode"
                                    placeholder="Select a saved customer for the invoice" class="w-full"
                                    @update:model-value="onCustomerChange" />
                            </UFormField>

                            <UFormField label="Customer Name" name="customerName">
                                <UInput v-model="state.customerName" placeholder="Enter customer name" :disabled="!editMode"
                                    class="w-full" />
                            </UFormField>

                            <UFormField label="Customer Email" name="customerEmail">
                                <UInput v-model="state.customerEmail" placeholder="Enter customer email" :disabled="!editMode"
                                    class="w-full" />
                            </UFormField>

                            <UFormField label="Customer Phone" name="customerPhone">
                                <UInput v-model="state.customerPhone" placeholder="Enter customer phone" :disabled="!editMode"
                                    class="w-full" />
                            </UFormField>

                            <UFormField label="Customer Address" name="customerAddress">
                                <UTextarea v-model="state.customerAddress" class="w-full" :ui="{ base: 'resize-none' }"
                                    placeholder="Enter customer address" :disabled="!editMode" />
                            </UFormField>

                            <UFormField v-if="editMode" name="shouldSaveCustomer">
                                <UCheckbox :model-value="Boolean(state.shouldSaveCustomer)"
                                    @update:model-value="(value) => { state.shouldSaveCustomer = Boolean(value) }">
                                    <template #label>Save Customer</template>
                                    <template #description>
                                        This will create new customers or update existing customers with new details.
                                    </template>
                                </UCheckbox>
                            </UFormField>
                        </div>
                    </div>

                    <USeparator class="order-5 lg:hidden" />
                    <USeparator class="order-7 lg:hidden" />

                    <div class="space-y-5 order-8">
                        <h2 class="text-lg font-bold">Invoice Items</h2>
                        <VueDraggable v-model="itemsRef" :animation="150" handle=".item-drag-handle" :disabled="!editMode"
                            tag="div" class="flex flex-col gap-2" role="list">
                            <div v-for="(it, idx) in itemsRef" :key="`item_${it.id}`"
                                class="flex items-center gap-2 rounded-md border border-default p-3">
                                <button v-if="editMode" type="button"
                                    class="item-drag-handle cursor-grab active:cursor-grabbing text-muted hover:text-default touch-none shrink-0"
                                    aria-label="Drag to reorder">
                                    <UIcon name="i-lucide-grip-vertical" class="size-4" />
                                </button>
                                <div class="min-w-0 flex-1">
                                    <div class="text-sm font-medium">{{ it.description }}</div>
                                    <div class="text-sm text-muted">{{ makeItemText(it) }}</div>
                                </div>
                                <div v-if="editMode" class="flex items-center gap-1">
                                    <UButton size="sm" square color="neutral" variant="ghost" icon="i-lucide-pencil"
                                        aria-label="Edit" @click="openItemDialog(idx)" />
                                    <UButton size="sm" square color="neutral" variant="ghost" icon="i-lucide-copy"
                                        aria-label="Duplicate Item" @click="duplicateItem(idx)" />
                                    <UButton size="sm" square color="error" variant="soft" icon="i-lucide-trash"
                                        aria-label="Remove" @click="removeItem(idx)" />
                                </div>
                            </div>
                        </VueDraggable>
                        <UModal v-model:open="itemDialogOpen" :title="`${editItemIndex != null ? 'Edit' : 'Add'} Item`">
                            <template #body>
                                <UForm v-if="editItem" :state="itemFormState" :schema="itemFormSchema" class="space-y-5"
                                    @submit="handleItemDialogSubmit">
                                    <UFormField label="Description" name="description">
                                        <UInput v-model="itemFormState.description" autofocus placeholder="Enter item description"
                                            class="w-full" />
                                    </UFormField>
                                    <UFormField label="Quantity" name="quantity">
                                        <UInput v-model="itemFormState.quantity" type="number" placeholder="Enter item quantity"
                                            class="w-full" />
                                    </UFormField>
                                    <UFormField label="Rate" name="rate">
                                        <UInput v-model="itemFormState.rate" type="number"
                                            placeholder="Enter item rate / unit price" class="w-full" />
                                    </UFormField>
                                    <UButton type="submit" block>
                                        <UIcon name="i-lucide-save" /> Save
                                    </UButton>
                                </UForm>
                            </template>
                        </UModal>
                        <UButton v-if="editMode" type="button" color="neutral" variant="soft" block
                            @click="openItemDialog(null)">
                            <UIcon name="i-lucide-plus" /> Add Item
                        </UButton>
                    </div>

                    <div class="space-y-5 order-9">
                        <h2 class="text-lg font-bold">Invoice Discounts</h2>
                        <div class="flex flex-col gap-2">
                            <div v-for="(it, idx) in discountsRef" :key="`discount_${it.id}`"
                                class="flex items-center gap-2 rounded-md border border-default p-3">
                                <div class="min-w-0 flex-1">
                                    <div class="text-sm font-medium">{{ it.description }}</div>
                                    <div class="text-sm text-muted">{{ makeDiscountText(it) }}</div>
                                </div>
                                <div v-if="editMode" class="flex items-center gap-1">
                                    <UButton size="sm" square color="neutral" variant="ghost" icon="i-lucide-pencil"
                                        aria-label="Edit" @click="openDiscountDialog(idx)" />
                                    <UButton size="sm" square color="neutral" variant="ghost" icon="i-lucide-copy"
                                        aria-label="Duplicate Discount" @click="duplicateDiscount(idx)" />
                                    <UButton size="sm" square color="error" variant="soft" icon="i-lucide-trash"
                                        aria-label="Remove" @click="removeDiscount(idx)" />
                                </div>
                            </div>
                        </div>
                        <UModal v-model:open="discountDialogOpen"
                            :title="`${editDiscountIndex != null ? 'Edit' : 'Add'} Discount`">
                            <template #body>
                                <UForm v-if="editDiscount" :state="discountFormState" :schema="discountFormSchema"
                                    class="space-y-5" @submit="handleDiscountDialogSubmit">
                                    <UFormField label="Description" name="description">
                                        <UInput v-model="discountFormState.description" autofocus
                                            placeholder="Enter discount description" class="w-full" />
                                    </UFormField>
                                    <UFormField label="Amount" name="amount">
                                        <UInput v-model="discountFormState.amount" type="number"
                                            placeholder="Enter discount amount" class="w-full" />
                                    </UFormField>
                                    <UFormField label="Type" name="type">
                                        <USelect v-model="discountFormState.type" :items="discountTypeItems"
                                            placeholder="Select a discount type" class="w-full" />
                                    </UFormField>
                                    <UButton type="submit" block>
                                        <UIcon name="i-lucide-save" /> Save
                                    </UButton>
                                </UForm>
                            </template>
                        </UModal>
                        <UButton v-if="editMode" type="button" color="neutral" variant="soft" block
                            @click="openDiscountDialog(null)">
                            <UIcon name="i-lucide-plus" /> Add Discount
                        </UButton>
                    </div>
                </div>

                <USeparator />

                <div class="w-full flex justify-between flex-wrap">
                    <h2 class="text-2xl font-bold">Total:</h2>
                    <p class="text-2xl font-bold">{{ c.format(calculateInvoiceTotal(itemsRef, discountsRef),
                        state.currency) }}
                    </p>
                </div>

                <div v-if="editMode" class="flex flex-col gap-2 lg:flex-row lg:justify-end lg:gap-3">
                    <UButton type="submit" block class="lg:order-2 lg:w-auto" :disabled="isSubmitting" :loading="isSubmitting">
                        <UIcon v-if="!isSubmitting" name="i-lucide-save" />
                        Save
                    </UButton>
                    <UButton type="button" block class="lg:order-1 lg:w-auto" color="neutral" variant="outline" @click="cancelEdit">
                        <UIcon name="i-lucide-undo" /> Cancel Edit
                    </UButton>
                </div>
                <div v-else class="flex flex-col gap-2 lg:flex-row lg:justify-end lg:gap-3">
                    <UButton type="button" block class="lg:order-2 lg:w-auto" :disabled="isDownloading" :loading="isDownloading"
                        @click="downloadInvoice">
                        <UIcon v-if="!isDownloading" name="i-lucide-download" />
                        {{ isDownloading ? 'Downloading…' : 'Download' }}
                    </UButton>
                    <UButton type="button" block class="lg:order-1 lg:w-auto" color="neutral" variant="outline" @click="editMode = true">
                        <UIcon name="i-lucide-pencil" /> Edit
                    </UButton>
                </div>
            </div>
        </UCard>
    </UForm>
</template>
