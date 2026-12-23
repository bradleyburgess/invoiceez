import { CurrencyCode, type BusinessEditDto } from "~/api-client";

export const BUSINESS_ONE_ID = "11111111-1111-4111-8111-111111111111";
export const BUSINESS_TWO_ID = "22222222-2222-4222-8222-222222222222";

export const businessOne: BusinessEditDto = {
  id: BUSINESS_ONE_ID,
  name: "Acme Studio",
  tagline: "Design and development",
  address: "1 Main Road",
  email: "hello@acme.test",
  phone: "555-0101",
  website: "https://acme.test",
  defaultCurrency: CurrencyCode.Usd,
  defaultPaymentInstructions: "Pay by bank transfer",
};

export const businessTwo: BusinessEditDto = {
  id: BUSINESS_TWO_ID,
  name: "Northwind",
  tagline: "Consulting",
  address: "2 Side Street",
  email: "accounts@northwind.test",
  phone: "555-0102",
  website: "https://northwind.test",
  defaultCurrency: CurrencyCode.Eur,
  defaultPaymentInstructions: "Pay within 30 days",
};

export const newBusiness: BusinessEditDto = {
  id: null,
  name: "",
  tagline: "",
  address: "",
  email: "",
  phone: "",
  website: "",
  defaultCurrency: CurrencyCode.Usd,
  defaultPaymentInstructions: "",
};
