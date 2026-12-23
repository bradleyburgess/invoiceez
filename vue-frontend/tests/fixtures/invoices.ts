import {
  CurrencyCode,
  InvoiceDiscountType,
  InvoicePaymentStatus,
  type InvoiceEditDto,
  type InvoiceSummaryDto,
} from "~/api-client";
import { BUSINESS_ONE_ID } from "./businesses";
import { CUSTOMER_ONE_ID } from "./customers";

export const INVOICE_ONE_ID = "55555555-5555-4555-8555-555555555555";
export const INVOICE_TWO_ID = "66666666-6666-4666-8666-666666666666";
export const INVOICE_THREE_ID = "77777777-7777-4777-8777-777777777777";
export const ITEM_ONE_ID = "88888888-8888-4888-8888-888888888888";
export const ITEM_TWO_ID = "99999999-9999-4999-8999-999999999999";
export const DISCOUNT_ONE_ID = "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa";

export const invoiceSummaries: InvoiceSummaryDto[] = [
  {
    id: INVOICE_ONE_ID,
    invoiceNumber: "INV-1001",
    invoiceDate: "2026-01-15T00:00:00.000Z",
    paymentStatus: InvoicePaymentStatus.Paid,
    totalAmount: 180,
    itemCount: 2,
    discountCount: 1,
    currency: CurrencyCode.Usd,
    customerId: CUSTOMER_ONE_ID,
    customerName: "Alice Customer",
    businessId: BUSINESS_ONE_ID,
    businessName: "Acme Studio",
    userId: "user-1",
    createdAtUtc: "2026-01-15T10:00:00.000Z",
    modifiedAtUtc: "2026-01-20T10:00:00.000Z",
  },
  {
    id: INVOICE_TWO_ID,
    invoiceNumber: "INV-1002",
    invoiceDate: "2026-02-20T00:00:00.000Z",
    paymentStatus: InvoicePaymentStatus.Unpaid,
    totalAmount: 250,
    itemCount: 1,
    discountCount: 0,
    currency: CurrencyCode.Usd,
    customerId: CUSTOMER_ONE_ID,
    customerName: "Bob Buyer",
    businessId: BUSINESS_ONE_ID,
    businessName: "Northwind",
    userId: "user-1",
    createdAtUtc: "2026-02-20T10:00:00.000Z",
    modifiedAtUtc: "2026-02-22T10:00:00.000Z",
  },
  {
    id: INVOICE_THREE_ID,
    invoiceNumber: "INV-1003",
    invoiceDate: "2026-03-10T00:00:00.000Z",
    paymentStatus: InvoicePaymentStatus.Unpaid,
    totalAmount: 90,
    itemCount: 1,
    discountCount: 0,
    currency: CurrencyCode.Eur,
    customerId: CUSTOMER_ONE_ID,
    customerName: "Alice Customer",
    businessId: BUSINESS_ONE_ID,
    businessName: "Acme Studio",
    userId: "user-1",
    createdAtUtc: "2026-03-10T10:00:00.000Z",
    modifiedAtUtc: "2026-03-11T10:00:00.000Z",
  },
];

export const invoiceOne: InvoiceEditDto = {
  id: INVOICE_ONE_ID,
  invoiceNumber: "INV-1001",
  invoiceDate: "2026-01-15T00:00:00.000Z",
  paymentStatus: InvoicePaymentStatus.Paid,
  currency: CurrencyCode.Usd,
  paymentInstructions: "Pay by bank transfer",
  businessId: BUSINESS_ONE_ID,
  businessName: "Acme Studio",
  businessTagline: "Design and development",
  businessAddress: "1 Main Road",
  businessEmail: "hello@acme.test",
  businessPhone: "555-0101",
  businessWebsite: "https://acme.test",
  customerId: CUSTOMER_ONE_ID,
  customerName: "Alice Customer",
  customerEmail: "alice@example.test",
  customerPhone: "555-0201",
  customerAddress: "10 Customer Lane",
  items: [
    {
      id: ITEM_ONE_ID,
      description: "Design work",
      quantity: 2,
      rate: 100,
      invoiceId: INVOICE_ONE_ID,
      order: 0,
    },
    {
      id: ITEM_TWO_ID,
      description: "Hosting",
      quantity: 1,
      rate: 30,
      invoiceId: INVOICE_ONE_ID,
      order: 1,
    },
  ],
  discounts: [
    {
      id: DISCOUNT_ONE_ID,
      description: "Deposit",
      amount: 50,
      type: InvoiceDiscountType.Fixed,
      invoiceId: INVOICE_ONE_ID,
    },
  ],
};

export const newInvoice: InvoiceEditDto = {
  invoiceNumber: "",
  invoiceDate: "2026-04-01",
  currency: CurrencyCode.Usd,
  paymentInstructions: "",
  customerId: undefined,
  customerName: "",
  customerEmail: "",
  customerPhone: "",
  customerAddress: "",
  paymentStatus: InvoicePaymentStatus.Unpaid,
  businessId: undefined,
  businessName: "",
  businessEmail: "",
  businessPhone: "",
  businessAddress: "",
  businessWebsite: "",
  businessTagline: "",
  items: [],
  discounts: [],
};
