import { describe, expect, it, vi } from "vitest";
import { renderSuspended } from "@nuxt/test-utils/runtime";
import { screen, waitFor, within } from "@testing-library/vue";
import userEvent from "@testing-library/user-event";
import BusinessForm from "~/components/business/BusinessForm.vue";
import { businessOne, newBusiness } from "../fixtures/businesses";

describe("BusinessForm", () => {
  it("validates required fields before creating a business", async () => {
    const user = userEvent.setup();
    const onSubmit = vi.fn();
    await renderSuspended(BusinessForm, {
      props: {
        initialValues: newBusiness,
        newEntity: true,
        onSubmit,
        onDestroy: vi.fn(),
      },
    });

    await user.click(screen.getByRole("button", { name: "Save" }));

    expect((await screen.findAllByText("Required")).length).toBeGreaterThan(0);
    expect(onSubmit).not.toHaveBeenCalled();
  });

  it("submits a valid new business", async () => {
    const user = userEvent.setup();
    const onSubmit = vi.fn();
    await renderSuspended(BusinessForm, {
      props: {
        initialValues: newBusiness,
        newEntity: true,
        onSubmit,
        onDestroy: vi.fn(),
      },
    });

    await user.type(screen.getByLabelText("Name"), "New Studio");
    await user.type(screen.getByLabelText("Address"), "3 New Road");
    await user.type(screen.getByLabelText("Email"), "new@studio.test");
    await user.type(screen.getByLabelText("Phone"), "555-0300");
    await user.click(screen.getByRole("button", { name: "Save" }));

    await waitFor(() => expect(onSubmit).toHaveBeenCalledTimes(1));
    expect(onSubmit.mock.calls[0]![0]).toMatchObject({
      name: "New Studio",
      address: "3 New Road",
      email: "new@studio.test",
      phone: "555-0300",
      defaultCurrency: "USD",
    });
  });

  it("starts existing businesses read-only and restores values when canceling edit", async () => {
    const user = userEvent.setup();
    await renderSuspended(BusinessForm, {
      props: {
        initialValues: businessOne,
        newEntity: false,
        onSubmit: vi.fn(),
        onDestroy: vi.fn(),
      },
    });

    const name = screen.getByLabelText("Name");
    expect(name).toBeDisabled();
    expect(name).toHaveValue("Acme Studio");

    await user.click(screen.getByRole("button", { name: "Edit Business" }));
    expect(name).toBeEnabled();
    await user.clear(name);
    await user.type(name, "Changed");
    await user.click(screen.getByRole("button", { name: "Cancel Edit" }));

    expect(name).toHaveValue("Acme Studio");
    expect(name).toBeDisabled();
  });

  it("only deletes a business after confirmation", async () => {
    const user = userEvent.setup();
    const onDestroy = vi.fn().mockResolvedValue(undefined);
    await renderSuspended(BusinessForm, {
      props: {
        initialValues: businessOne,
        newEntity: false,
        onSubmit: vi.fn(),
        onDestroy,
      },
    });

    await user.click(screen.getByRole("button", { name: "Delete Business" }));
    const dialog = await screen.findByRole("alertdialog");
    await user.click(within(dialog).getByRole("button", { name: "Cancel" }));
    expect(onDestroy).not.toHaveBeenCalled();

    await user.click(screen.getByRole("button", { name: "Delete Business" }));
    const confirmDialog = await screen.findByRole("alertdialog");
    await user.click(within(confirmDialog).getByRole("button", { name: "Delete" }));
    expect(onDestroy).toHaveBeenCalledTimes(1);
  });
});
