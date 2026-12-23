import { describe, expect, it, vi } from "vitest";
import { renderSuspended } from "@nuxt/test-utils/runtime";
import { screen, waitFor, within } from "@testing-library/vue";
import userEvent from "@testing-library/user-event";
import CustomerForm from "~/components/customer/CustomerForm.vue";
import { customerOne, newCustomer } from "../fixtures/customers";

describe("CustomerForm", () => {
  it("validates required fields before creating a customer", async () => {
    const user = userEvent.setup();
    const onSubmit = vi.fn();
    await renderSuspended(CustomerForm, {
      props: {
        initialValues: newCustomer,
        newEntity: true,
        onSubmit,
        onDestroy: vi.fn(),
      },
    });

    await user.click(screen.getByRole("button", { name: "Save" }));

    expect((await screen.findAllByText("Required")).length).toBe(4);
    expect(onSubmit).not.toHaveBeenCalled();
  });

  it("rejects an invalid email address", async () => {
    const user = userEvent.setup();
    const onSubmit = vi.fn();
    await renderSuspended(CustomerForm, {
      props: {
        initialValues: newCustomer,
        newEntity: true,
        onSubmit,
        onDestroy: vi.fn(),
      },
    });

    await user.type(screen.getByLabelText("Name"), "New Customer");
    await user.type(screen.getByLabelText("Address"), "3 New Road");
    await user.type(screen.getByLabelText("Email"), "not-an-email");
    await user.type(screen.getByLabelText("Phone"), "555-0300");
    await user.click(screen.getByRole("button", { name: "Save" }));

    expect(await screen.findByText("Please enter a valid email")).toBeInTheDocument();
    expect(onSubmit).not.toHaveBeenCalled();
  });

  it("submits a valid new customer", async () => {
    const user = userEvent.setup();
    const onSubmit = vi.fn();
    await renderSuspended(CustomerForm, {
      props: {
        initialValues: newCustomer,
        newEntity: true,
        onSubmit,
        onDestroy: vi.fn(),
      },
    });

    await user.type(screen.getByLabelText("Name"), "New Customer");
    await user.type(screen.getByLabelText("Address"), "3 New Road");
    await user.type(screen.getByLabelText("Email"), "new@example.test");
    await user.type(screen.getByLabelText("Phone"), "555-0300");
    await user.click(screen.getByRole("button", { name: "Save" }));

    await waitFor(() => expect(onSubmit).toHaveBeenCalledTimes(1));
    expect(onSubmit.mock.calls[0]![0]).toMatchObject({
      name: "New Customer",
      address: "3 New Road",
      email: "new@example.test",
      phone: "555-0300",
    });
  });

  it("starts existing customers read-only and restores values when canceling edit", async () => {
    const user = userEvent.setup();
    await renderSuspended(CustomerForm, {
      props: {
        initialValues: customerOne,
        newEntity: false,
        onSubmit: vi.fn(),
        onDestroy: vi.fn(),
      },
    });

    const name = screen.getByLabelText("Name");
    expect(name).toBeDisabled();
    expect(name).toHaveValue("Alice Customer");

    await user.click(screen.getByRole("button", { name: "Edit Customer" }));
    expect(name).toBeEnabled();
    await user.clear(name);
    await user.type(name, "Changed");
    await user.click(screen.getByRole("button", { name: "Cancel Edit" }));

    expect(name).toHaveValue("Alice Customer");
    expect(name).toBeDisabled();
  });

  it("only deletes a customer after confirmation", async () => {
    const user = userEvent.setup();
    const onDestroy = vi.fn().mockResolvedValue(undefined);
    await renderSuspended(CustomerForm, {
      props: {
        initialValues: customerOne,
        newEntity: false,
        onSubmit: vi.fn(),
        onDestroy,
      },
    });

    await user.click(screen.getByRole("button", { name: "Delete Customer" }));
    const dialog = await screen.findByRole("dialog");
    await user.click(within(dialog).getByRole("button", { name: "Cancel" }));
    expect(onDestroy).not.toHaveBeenCalled();

    await user.click(screen.getByRole("button", { name: "Delete Customer" }));
    const confirmDialog = await screen.findByRole("dialog");
    await user.click(within(confirmDialog).getByRole("button", { name: "Delete" }));
    expect(onDestroy).toHaveBeenCalledTimes(1);
  });
});
