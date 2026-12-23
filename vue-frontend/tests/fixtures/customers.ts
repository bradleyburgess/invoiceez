import type { CustomerDto, CustomerEditDto } from "~/api-client";

export const CUSTOMER_ONE_ID = "33333333-3333-4333-8333-333333333333";
export const CUSTOMER_TWO_ID = "44444444-4444-4444-8444-444444444444";

export const customerOne: CustomerDto = {
  id: CUSTOMER_ONE_ID,
  name: "Alice Customer",
  email: "alice@example.test",
  phone: "555-0201",
  address: "10 Customer Lane",
};

export const customerTwo: CustomerDto = {
  id: CUSTOMER_TWO_ID,
  name: "Bob Buyer",
  email: "bob@example.test",
  phone: "555-0202",
  address: "20 Buyer Avenue",
};

export const newCustomer: CustomerEditDto = {
  id: null,
  name: "",
  email: "",
  phone: "",
  address: "",
};
