<script setup lang="ts">
import { CalendarDate, parseDate } from "@internationalized/date"
import * as z from "zod";
import { toTypedSchema } from '@vee-validate/zod';
import { Field, Form } from 'vee-validate'
import type { SubmissionHandler } from 'vee-validate'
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
const customerItems = computed(() => [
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

const initialValues = ref<InvoiceEditDto>({
    ...invoice,
    invoiceDate: invoice.invoiceDate ? invoice.invoiceDate.split("T")[0] : undefined,
    shouldSaveBusiness: !invoice.businessId,
});

watch(() => invoice, (newVal) => initialValues.value = { ...newVal });

const newEntity = !invoice.id;
const editMode = ref<boolean>(newEntity);
const isSubmitting = ref<boolean>(false);

const handleInvoiceSubmit: SubmissionHandler = async (values) => {
    const _values = (values as InvoiceEditDto);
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

async function duplicateInvoice() {
    l.setLoading();
    const { data } = await api.invoices.duplicateInvoice(invoice.id!);
    navigateTo(`/invoices/${data?.data?.id ?? ''}`);
}

const shouldUpdateBusinessCheckboxDisabled = ref<boolean>(!invoice.businessId);

// ====================================================================================================================
// Form Schemas =======================================================================================================
// ====================================================================================================================
const invoiceNumberError = ref<string | null>(null);
const formSchema = toTypedSchema(z.object({
    id: z.string().uuid().nullish(),
    invoiceNumber: z.string().min(4, "Must be at least 4 characters").refine(async (val) => {
        const [isValid, message] = await validateInvoiceNumber(val, invoice.id);
        if (isValid) return true;
        invoiceNumberError.value = message;
        return false;
    }, { message: invoiceNumberError.value ?? "An invoice with that number already exists" }),
    invoiceDate: requiredStringSchema,
    currency: z.enum([CurrencyCode.Usd, CurrencyCode.Eur, CurrencyCode.Zar]),
    paymentInstructions: requiredStringSchema,
    customerId: z.string().nullish(),
    customerName: requiredStringSchema,
    customerPhone: requiredStringSchema,
    customerEmail: requiredStringSchema,
    customerAddress: requiredStringSchema,
    businessId: z.string().nullish(),
    shouldSaveCustomer: z.boolean().optional(),
    businessName: requiredStringSchema,
    businessTagline: z.string().nullish(),
    businessEmail: emailSchema,
    businessPhone: requiredStringSchema,
    businessAddress: requiredStringSchema,
    businessWebsite: z.string().nullish(),
    shouldSaveBusiness: z.boolean().optional(),
    paymentStatus: z.enum(['Paid', 'Unpaid']),
}));

const itemFormSchema = toTypedSchema(z.object({
    id: z.string().uuid().nullable(),
    description: z.string(),
    quantity: z.number().multipleOf(0.01).positive("Must be a positive number"),
    rate: currencySchema,
}));

const discountFormSchema = toTypedSchema(z.object({
    id: z.string().uuid().nullable(),
    description: z.string(),
    amount: currencySchema,
    type: z.enum(['Fixed', 'Percentage']),
}));

// ====================================================================================================================
// Calendar Component =================================================================================================
// ====================================================================================================================

const today = new Date();

const getMinCalendarValue = () => new CalendarDate(1900, 1, 1);
const getMaxCalendarValue = () => new CalendarDate(today.getFullYear() + 1, today.getMonth() + 1, today.getDate())

const datePlaceholder = ref()


type SetFieldValues<T> = (path: string, value: T) => void;

async function onGenerate(date: string, setFieldValue: SetFieldValues<string>) {
    const result = await generateInvoiceNumber(date)
    setFieldValue('invoiceNumber', result);
}

// ====================================================================================================================
// Invoice Items ======================================================================================================
// ====================================================================================================================
const sortedInitialItems = [...(invoice.items ?? [])].sort((a, b) => (a.order ?? 0) - (b.order ?? 0));
const itemsRef = ref<InvoiceItemEditDto[]>(sortedInitialItems);

const itemDialogOpen = ref<boolean>(false);
const editItem = ref<InvoiceItemEditDto | null>(null);
const editItemIndex = ref<number | null>(null);

function openItemDialog(index: number | null) {
    if (index != null) {
        editItemIndex.value = index;
        editItem.value = { ...itemsRef.value[index]! };
    } else {
        editItem.value = { id: blankUuid(), description: undefined, quantity: undefined, rate: undefined, order: itemsRef.value.length };
    }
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

async function handleItemDialogSubmit(values: InvoiceItemEditDto) {
    if (editItemIndex.value == null) {
        itemsRef.value.push({ ...values, invoiceId: invoice.id ?? blankUuid() });
    } else {
        itemsRef.value[editItemIndex.value] = { ...values, invoiceId: invoice.id ?? blankUuid() };
    }
    editItem.value = null;
    editItemIndex.value = null;
    itemDialogOpen.value = false;
}

const selectedCurrencyRef = ref<CurrencyCode | undefined>(invoice.currency);

function makeItemText(item: InvoiceItemEditDto) {
    return `${item.quantity ?? 0} @ ${c.format(item.rate ?? 0, selectedCurrencyRef.value)}`;
}

// ====================================================================================================================
// Invoice Discounts ==================================================================================================
// ====================================================================================================================
const discountsRef = ref<InvoiceDiscountEditDto[]>([...invoice.discounts ?? []]);

const discountDialogOpen = ref<boolean>(false);
const editDiscount = ref<InvoiceDiscountEditDto | null>(null);
const editDiscountIndex = ref<number | null>(null);

function openDiscountDialog(index: number | null) {
    if (index != null) {
        editDiscountIndex.value = index;
        editDiscount.value = { ...discountsRef.value[index]! };
    } else {
        editDiscount.value = { id: blankUuid(), description: undefined, amount: undefined, type: undefined };
    }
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

async function handleDiscountDialogSubmit(values: InvoiceDiscountEditDto) {
    if (editDiscountIndex.value == null) {
        discountsRef.value.push({ ...values, invoiceId: invoice.id ?? blankUuid() });
    } else {
        discountsRef.value[editDiscountIndex.value] = { ...values, invoiceId: invoice.id ?? blankUuid() };
    }
    editDiscount.value = null;
    editDiscountIndex.value = null;
    discountDialogOpen.value = false;
}

function makeDiscountText(discount: InvoiceDiscountEditDto) {
    if (discount.type == InvoiceDiscountType.Percentage)
        return `${discount.amount?.toFixed(2)}%`;
    return c.format(discount.amount ?? 0, selectedCurrencyRef.value);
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
    <Form v-slot="{ resetForm, setFieldValue, values: invoiceValues }" class="h-full flex justify-center"
        :initial-values="initialValues" :validation-schema="formSchema" @submit="handleInvoiceSubmit">
        <Field v-slot="{ field }" name="id">
            <input type="hidden" v-bind="field">
        </Field>
        <UCard class="w-full max-w-md mx-auto">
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
                            aria-label="Cancel Edit"
                            @click="() => { resetForm({ values: initialValues }); editMode = false }">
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
                <Field v-slot="{ componentField, errorMessage }" name="businessId">
                    <UFormField label="Business" :error="errorMessage">
                        <USelect v-bind="componentField" :items="businessItems" :disabled="!editMode"
                            placeholder="Select the business of the invoice" class="w-full" @update:model-value="(v) => {
                                if (v) {
                                    const business = businesses.find(b => b.id == v);
                                    setFieldValue('businessId', v);
                                    setFieldValue('currency', business?.defaultCurrency);
                                    setFieldValue('paymentInstructions', business?.defaultPaymentInstructions ?? '');
                                    setFieldValue('businessName', business?.name ?? '');
                                    setFieldValue('businessEmail', business?.email ?? '');
                                    setFieldValue('businessPhone', business?.phone ?? '');
                                    setFieldValue('businessAddress', business?.address ?? '');
                                    setFieldValue('shouldSaveBusiness', !business);
                                    shouldUpdateBusinessCheckboxDisabled = !business;
                                } else {
                                    setFieldValue('businessId', undefined);
                                    setFieldValue('shouldSaveBusiness', true);
                                    shouldUpdateBusinessCheckboxDisabled = true;
                                }
                            }" />
                    </UFormField>
                </Field>

                <Field v-slot="{ field, errorMessage }" name="businessName">
                    <UFormField label="Business Name" :error="errorMessage">
                        <UInput v-bind="field" placeholder="Enter business name" :disabled="!editMode" class="w-full" />
                    </UFormField>
                </Field>

                <Field v-slot="{ field, errorMessage }" name="businessTagline">
                    <UFormField label="Business Tagline" :error="errorMessage">
                        <UInput v-bind="field" placeholder="Enter business tagline" :disabled="!editMode" class="w-full" />
                    </UFormField>
                </Field>

                <Field v-slot="{ field, errorMessage }" name="businessEmail">
                    <UFormField label="Business Email" :error="errorMessage">
                        <UInput v-bind="field" placeholder="Enter business email" :disabled="!editMode" class="w-full" />
                    </UFormField>
                </Field>

                <Field v-slot="{ field, errorMessage }" name="businessPhone">
                    <UFormField label="Business Phone" :error="errorMessage">
                        <UInput v-bind="field" placeholder="Enter business phone" :disabled="!editMode" class="w-full" />
                    </UFormField>
                </Field>

                <Field v-slot="{ field, errorMessage }" name="businessWebsite">
                    <UFormField label="Business Website" :error="errorMessage">
                        <UInput v-bind="field" placeholder="Enter business website" :disabled="!editMode" class="w-full" />
                    </UFormField>
                </Field>

                <Field v-slot="{ field, errorMessage }" name="businessAddress">
                    <UFormField label="Business Address" :error="errorMessage">
                        <UTextarea v-bind="field" class="w-full" placeholder="Enter business address" :disabled="!editMode" />
                    </UFormField>
                </Field>

                <Field v-if="editMode" v-slot="{ value, handleChange, errorMessage }" type="checkbox"
                    name="shouldSaveBusiness">
                    <UFormField :error="errorMessage">
                        <UCheckbox :disabled="!editMode || shouldUpdateBusinessCheckboxDisabled"
                            :model-value="Boolean(value)" @update:model-value="handleChange">
                            <template #label>
                                <span :class="{ 'text-muted': shouldUpdateBusinessCheckboxDisabled }">Save Business</span>
                            </template>
                            <template #description>
                                This will create new business or update an existing business with new details.
                            </template>
                        </UCheckbox>
                    </UFormField>
                </Field>

                <Field v-slot="{ componentField, errorMessage }" v-model="selectedCurrencyRef" name="currency">
                    <UFormField label="Currency" :error="errorMessage">
                        <USelect v-bind="componentField" :items="currencyItems" :disabled="!editMode"
                            placeholder="Select a currency for the invoice" class="w-full" />
                    </UFormField>
                </Field>

                <div class="flex justify-between gap-4">
                    <Field v-slot="{ errorMessage }" name="invoiceDate">
                        <UFormField label="Invoice Date" :error="errorMessage">
                            <UPopover>
                                <UButton color="neutral" variant="outline" :disabled="!editMode" class="w-[240px] justify-start">
                                    {{ displayDate(invoiceValues.invoiceDate) }}
                                    <UIcon name="i-lucide-calendar" class="ms-auto size-4" />
                                </UButton>
                                <template #content>
                                    <UCalendar v-model:placeholder="datePlaceholder" :min-value="getMinCalendarValue()"
                                        :max-value="getMaxCalendarValue()"
                                        :model-value="invoiceValues.invoiceDate ? parseDate(invoiceValues.invoiceDate) : undefined"
                                        calendar-label="Invoice date" initial-focus :week-starts-on="1"
                                        :prevent-deselect="true" @update:model-value="(v) => {
                                            setFieldValue('invoiceDate', v ? v.toString() : undefined)
                                        }" />
                                </template>
                            </UPopover>
                        </UFormField>
                    </Field>

                    <Field v-if="!newEntity" v-slot="{ errorMessage }" name="paymentStatus">
                        <UFormField label="Paid" :error="errorMessage">
                            <USwitch :disabled="!editMode"
                                :model-value="invoiceValues.paymentStatus === InvoicePaymentStatus.Paid"
                                @update:model-value="(v) => setFieldValue('paymentStatus', v ? InvoicePaymentStatus.Paid : InvoicePaymentStatus.Unpaid)" />
                        </UFormField>
                    </Field>
                </div>

                <Field v-slot="{ field, errorMessage }" name="invoiceNumber">
                    <UFormField label="Invoice Number" :error="errorMessage">
                        <div class="flex gap-4 items-start">
                            <UInput v-bind="field" placeholder="Enter the invoice number" :disabled="!editMode"
                                class="flex-1" />
                            <UButton v-if="editMode" type="button" @click="onGenerate(invoiceValues.invoiceDate, setFieldValue)">
                                <UIcon name="i-lucide-refresh-cw" />
                                Generate
                            </UButton>
                        </div>
                    </UFormField>
                </Field>

                <Field v-slot="{ field, errorMessage }" name="paymentInstructions">
                    <UFormField label="Payment Instructions" :error="errorMessage">
                        <UTextarea v-bind="field" class="w-full" placeholder="Enter payment instructions"
                            :disabled="!editMode" />
                    </UFormField>
                </Field>

                <USeparator />

                <Field v-slot="{ componentField, errorMessage }" name="customerId">
                    <UFormField label="Customer" :error="errorMessage">
                        <USelect v-bind="componentField" :items="customerItems" :disabled="!editMode"
                            placeholder="Select a saved customer for the invoice" class="w-full" @update:model-value="(v) => {
                                if (v) {
                                    const customer = customers.find(c => c.id == v);
                                    setFieldValue('customerId', v);
                                    setFieldValue('customerName', customer?.name ?? '');
                                    setFieldValue('customerEmail', customer?.email ?? '');
                                    setFieldValue('customerPhone', customer?.phone ?? '');
                                    setFieldValue('customerAddress', customer?.address ?? '');
                                } else {
                                    setFieldValue('customerId', null);
                                }
                            }" />
                    </UFormField>
                </Field>

                <Field v-slot="{ field, errorMessage }" name="customerName">
                    <UFormField label="Customer Name" :error="errorMessage">
                        <UInput v-bind="field" placeholder="Enter customer name" :disabled="!editMode" class="w-full" />
                    </UFormField>
                </Field>

                <Field v-slot="{ field, errorMessage }" name="customerEmail">
                    <UFormField label="Customer Email" :error="errorMessage">
                        <UInput v-bind="field" placeholder="Enter customer email" :disabled="!editMode" class="w-full" />
                    </UFormField>
                </Field>

                <Field v-slot="{ field, errorMessage }" name="customerPhone">
                    <UFormField label="Customer Phone" :error="errorMessage">
                        <UInput v-bind="field" placeholder="Enter customer phone" :disabled="!editMode" class="w-full" />
                    </UFormField>
                </Field>

                <Field v-slot="{ field, errorMessage }" name="customerAddress">
                    <UFormField label="Customer Address" :error="errorMessage">
                        <UTextarea v-bind="field" class="w-full" placeholder="Enter customer address" :disabled="!editMode" />
                    </UFormField>
                </Field>

                <Field v-if="editMode" v-slot="{ value, handleChange, errorMessage }" type="checkbox"
                    name="shouldSaveCustomer">
                    <UFormField :error="errorMessage">
                        <UCheckbox :model-value="Boolean(value)" @update:model-value="handleChange">
                            <template #label>Save Customer</template>
                            <template #description>
                                This will create new customers or update existing customers with new details.
                            </template>
                        </UCheckbox>
                    </UFormField>
                </Field>

                <USeparator />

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
                    <Form v-if="editItem" :initial-values="editItem" :validation-schema="itemFormSchema"
                        class="space-y-5" @submit="handleItemDialogSubmit">
                        <Field v-slot="{ field }" name="id">
                            <input type="hidden" v-bind="field">
                        </Field>
                        <Field v-slot="{ field, errorMessage }" name="description">
                            <UFormField label="Description" :error="errorMessage">
                                <UInput v-bind="field" autofocus placeholder="Enter item description" class="w-full" />
                            </UFormField>
                        </Field>
                        <Field v-slot="{ field, errorMessage }" name="quantity">
                            <UFormField label="Quantity" :error="errorMessage">
                                <UInput v-bind="field" type="number" placeholder="Enter item quantity" class="w-full" />
                            </UFormField>
                        </Field>
                        <Field v-slot="{ field, errorMessage }" name="rate">
                            <UFormField label="Rate" :error="errorMessage">
                                <UInput v-bind="field" type="number" placeholder="Enter item rate / unit price" class="w-full" />
                            </UFormField>
                        </Field>
                        <UButton type="submit" block>
                            <UIcon name="i-lucide-save" /> Save
                        </UButton>
                    </Form>
                    </template>
                </UModal>
                <UButton v-if="editMode" type="button" color="neutral" variant="soft" block
                    @click="openItemDialog(null)">
                    <UIcon name="i-lucide-plus" /> Add Item
                </UButton>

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
                    <Form v-if="editDiscount" :initial-values="editDiscount" :validation-schema="discountFormSchema"
                        class="space-y-5" @submit="handleDiscountDialogSubmit">
                        <Field v-slot="{ field }" name="id">
                            <input type="hidden" v-bind="field">
                        </Field>
                        <Field v-slot="{ field, errorMessage }" name="description">
                            <UFormField label="Description" :error="errorMessage">
                                <UInput v-bind="field" autofocus placeholder="Enter discount description" class="w-full" />
                            </UFormField>
                        </Field>
                        <Field v-slot="{ field, errorMessage }" name="amount">
                            <UFormField label="Amount" :error="errorMessage">
                                <UInput v-bind="field" type="number" placeholder="Enter discount amount" class="w-full" />
                            </UFormField>
                        </Field>
                        <Field v-slot="{ componentField, errorMessage }" name="type">
                            <UFormField label="Type" :error="errorMessage">
                                <USelect v-bind="componentField" :items="discountTypeItems"
                                    placeholder="Select a discount type" class="w-full" />
                            </UFormField>
                        </Field>
                        <UButton type="submit" block>
                            <UIcon name="i-lucide-save" /> Save
                        </UButton>
                    </Form>
                    </template>
                </UModal>
                <UButton v-if="editMode" type="button" color="neutral" variant="soft" block
                    @click="openDiscountDialog(null)">
                    <UIcon name="i-lucide-plus" /> Add Discount
                </UButton>

                <USeparator />

                <div class="w-full flex justify-between flex-wrap">
                    <h2 class="text-2xl font-bold">Total:</h2>
                    <p class="text-2xl font-bold">{{ c.format(calculateInvoiceTotal(itemsRef, discountsRef),
                        invoice.currency) }}
                    </p>
                </div>

                <UFieldGroup v-if="editMode" class="w-full" orientation="vertical">
                    <UButton type="submit" block :disabled="isSubmitting" :loading="isSubmitting">
                        <UIcon v-if="!isSubmitting" name="i-lucide-save" />
                        Save
                    </UButton>
                    <UButton type="button" block color="neutral" variant="outline"
                        @click="() => { resetForm({ values: initialValues }); editMode = false }">
                        <UIcon name="i-lucide-undo" /> Cancel Edit
                    </UButton>
                </UFieldGroup>
                <UFieldGroup v-else class="w-full" orientation="vertical">
                    <UButton type="button" block :disabled="isDownloading" :loading="isDownloading"
                        @click="downloadInvoice">
                        <UIcon v-if="!isDownloading" name="i-lucide-download" />
                        {{ isDownloading ? 'Downloading…' : 'Download' }}
                    </UButton>
                    <UButton type="button" block color="neutral" variant="outline" @click="editMode = true">
                        <UIcon name="i-lucide-pencil" /> Edit
                    </UButton>
                </UFieldGroup>
            </div>
        </UCard>
    </Form>
</template>
