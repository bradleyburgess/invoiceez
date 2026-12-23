import { describe, expect, it, vi } from "vitest";
import { renderSuspended } from "@nuxt/test-utils/runtime";
import { screen, waitFor, within } from "@testing-library/vue";
import userEvent from "@testing-library/user-event";
import InvoiceForm from "~/components/invoice/InvoiceForm.vue";
import type { BusinessDto, CustomerDto, InvoiceEditDto } from "~/api-client";
import { businessOne } from "../fixtures/businesses";
import { customerOne, customerTwo } from "../fixtures/customers";
import { invoiceOne, newInvoice } from "../fixtures/invoices";

function renderForm(overrides: {
  invoice?: typeof invoiceOne;
  customers?: CustomerDto[];
  onSubmit?: ReturnType<typeof vi.fn>;
  generateInvoiceNumber?: ReturnType<typeof vi.fn>;
  validateInvoiceNumber?: ReturnType<typeof vi.fn>;
} = {}) {
  return renderSuspended(InvoiceForm, {
    props: {
      invoice: overrides.invoice ?? invoiceOne,
      businesses: [businessOne as BusinessDto],
      customers: overrides.customers ?? [customerOne],
      onSubmit: (overrides.onSubmit ?? vi.fn()) as (invoice: InvoiceEditDto) => unknown,
      generateInvoiceNumber: (overrides.generateInvoiceNumber ?? vi.fn().mockResolvedValue("INV-9999")) as (date: string) => Promise<string>,
      validateInvoiceNumber: (overrides.validateInvoiceNumber ?? vi.fn().mockResolvedValue([true, null])) as (
        invoiceNumber: string,
        invoiceId?: string | null
      ) => Promise<[boolean, string | null]>,
    },
  });
}

describe("InvoiceForm", () => {
  it("renders existing items and the calculated total", async () => {
    await renderForm();
    expect(screen.getByText("Design work")).toBeInTheDocument();
    expect(screen.getByText("Hosting")).toBeInTheDocument();
    expect(screen.getByText("$180.00")).toBeInTheDocument();
  });

  it("adds an item through the modal and submits ordered numeric items", async () => {
    const user = userEvent.setup();
    const onSubmit = vi.fn().mockResolvedValue(undefined);
    await renderForm({ onSubmit });

    await user.click(screen.getByRole("button", { name: "Edit Invoice" }));
    await user.click(screen.getByRole("button", { name: /Add Item/i }));

    const dialog = await screen.findByRole("dialog");
    await user.type(within(dialog).getByLabelText("Description"), "Extra work");
    await user.type(within(dialog).getByLabelText("Quantity"), "2");
    await user.type(within(dialog).getByLabelText("Rate"), "50");
    await user.click(within(dialog).getByRole("button", { name: /Save/i }));

    await waitFor(() => expect(screen.queryByRole("dialog")).not.toBeInTheDocument());
    expect(screen.getByText("Extra work")).toBeInTheDocument();
    expect(screen.getByText("$280.00")).toBeInTheDocument();

    const saveButtons = screen.getAllByRole("button", { name: "Save" });
    await user.click(saveButtons[saveButtons.length - 1]!);

    await waitFor(() => expect(onSubmit).toHaveBeenCalledTimes(1));
    const submitted = onSubmit.mock.calls[0]![0];
    expect(submitted.items).toHaveLength(3);
    expect(submitted.items.map((item: { order: number }) => item.order)).toEqual([0, 1, 2]);
    expect(submitted.items[2]).toMatchObject({
      description: "Extra work",
      quantity: 2,
      rate: 50,
    });
    expect(typeof submitted.items[2].quantity).toBe("number");
    expect(typeof submitted.items[2].rate).toBe("number");
    expect(submitted.discounts).toHaveLength(1);
  });

  it("generates an invoice number in edit mode", async () => {
    const user = userEvent.setup();
    const generateInvoiceNumber = vi.fn().mockResolvedValue("INV-9999");
    await renderForm({ generateInvoiceNumber });

    await user.click(screen.getByRole("button", { name: "Edit Invoice" }));
    await user.click(screen.getByRole("button", { name: /Generate/i }));

    await waitFor(() => expect(screen.getByLabelText("Invoice Number")).toHaveValue("INV-9999"));
    expect(generateInvoiceNumber).toHaveBeenCalledWith("2026-01-15");
  });

  it("prevents saving when invoice number validation fails", async () => {
    const user = userEvent.setup();
    const onSubmit = vi.fn();
    const validateInvoiceNumber = vi.fn().mockResolvedValue([false, "Already exists"]);
    await renderForm({ onSubmit, validateInvoiceNumber });

    await user.click(screen.getByRole("button", { name: "Edit Invoice" }));
    await user.click(screen.getByRole("button", { name: "Save Invoice" }));

    expect(await screen.findByText(/invoice with that number already exists/i)).toBeInTheDocument();
    expect(onSubmit).not.toHaveBeenCalled();
  });

  it("resets edits when canceling", async () => {
    const user = userEvent.setup();
    await renderForm();

    await user.click(screen.getByRole("button", { name: "Edit Invoice" }));
    const number = screen.getByLabelText("Invoice Number");
    await user.clear(number);
    await user.type(number, "CHANGED");
    await user.click(screen.getAllByRole("button", { name: "Cancel Edit" })[0]!);

    expect(screen.getByLabelText("Invoice Number")).toHaveValue("INV-1001");
    expect(screen.getByLabelText("Invoice Number")).toBeDisabled();
  });

  it("duplicates and removes an item in edit mode", async () => {
    const user = userEvent.setup();
    await renderForm();

    await user.click(screen.getByRole("button", { name: "Edit Invoice" }));
    await user.click(screen.getAllByRole("button", { name: "Duplicate Item" })[0]!);
    expect(screen.getByText("Design work (copy)")).toBeInTheDocument();

    await user.click(screen.getAllByRole("button", { name: "Remove" })[0]!);
    expect(screen.queryByText("Design work")).not.toBeInTheDocument();
  });

  it("starts new invoices in edit mode", async () => {
    await renderForm({ invoice: newInvoice as typeof invoiceOne });
    expect(screen.getByRole("button", { name: "Save Invoice" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Discard Invoice" })).toBeInTheDocument();
  });

  it("searches for a customer in the customer dropdown", async () => {
    const user = userEvent.setup();
    await renderForm({ customers: [customerOne, customerTwo] });

    await user.click(screen.getByRole("button", { name: "Edit Invoice" }));
    await user.click(screen.getByRole("button", { name: "Customer" }));

    const search = await screen.findByPlaceholderText("Search customers...");
    await user.type(search, "Bob");

    const option = await screen.findByRole("option", { name: /Bob Buyer/ });
    expect(screen.queryByRole("option", { name: /Alice Customer/ })).not.toBeInTheDocument();

    await user.click(option);
    await waitFor(() => expect(screen.getByLabelText("Customer Name")).toHaveValue("Bob Buyer"));
    expect(screen.getByLabelText("Customer Email")).toHaveValue("bob@example.test");
  });
});
