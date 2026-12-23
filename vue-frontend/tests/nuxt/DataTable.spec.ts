import { describe, expect, it, vi } from "vitest";
import { renderSuspended } from "@nuxt/test-utils/runtime";
import { screen, waitFor } from "@testing-library/vue";
import userEvent from "@testing-library/user-event";
import type { Component } from "vue";
import DataTable from "~/components/DataTable.vue";
import { invoiceSummaries } from "../fixtures/invoices";
import type { InvoiceSummaryDto } from "~/api-client";
import type { ColumnDef } from "@tanstack/vue-table";

const DataTableComponent = DataTable as unknown as Component;

const columns: ColumnDef<InvoiceSummaryDto>[] = [
  { accessorKey: "invoiceNumber", header: "Invoice #" },
  { accessorKey: "customerName", header: "Customer" },
  { accessorKey: "invoiceDate", header: "Date" },
];

describe("DataTable", () => {
  it("filters rows by global search and restores them when cleared", async () => {
    const user = userEvent.setup();
    await renderSuspended(DataTableComponent, {
      props: {
        columns,
        data: invoiceSummaries,
        showNew: true,
        newLink: "/invoices/new",
      },
    });

    expect(screen.getByText("INV-1001")).toBeInTheDocument();
    expect(screen.getByText("INV-1003")).toBeInTheDocument();

    const search = screen.getByPlaceholderText("Search...");
    await user.type(search, "Bob Buyer");

    await waitFor(() => expect(screen.queryByText("INV-1001")).not.toBeInTheDocument());
    expect(screen.getByText("INV-1002")).toBeInTheDocument();

    await user.clear(search);
    await waitFor(() => expect(screen.getByText("INV-1001")).toBeInTheDocument());
  });

  it("shows an empty state and respects optional controls", async () => {
    await renderSuspended(DataTableComponent, {
      props: {
        columns,
        data: [],
        showNew: false,
        showSearch: false,
        newLink: "/invoices/new",
      },
    });

    expect(screen.getByText("No results.")).toBeInTheDocument();
    expect(screen.queryByPlaceholderText("Search...")).not.toBeInTheDocument();
    expect(screen.queryByRole("link", { name: /new/i })).not.toBeInTheDocument();
  });

  it("invokes the row click handler with the selected row", async () => {
    const user = userEvent.setup();
    const rowClickHandler = vi.fn();
    await renderSuspended(DataTableComponent, {
      props: {
        columns,
        data: invoiceSummaries,
        showNew: true,
        newLink: "/invoices/new",
        rowClickHandler,
      },
    });

    await user.click(screen.getByText("INV-1002"));
    expect(rowClickHandler).toHaveBeenCalledTimes(1);
    expect(rowClickHandler.mock.calls[0]![0].original.id).toBe(invoiceSummaries[1]!.id);
  });

  it("links the New button to the supplied route", async () => {
    await renderSuspended(DataTableComponent, {
      props: {
        columns,
        data: invoiceSummaries,
        showNew: true,
        newLink: "/invoices/new",
      },
    });

    expect(screen.getByRole("link", { name: /new/i })).toHaveAttribute("href", "/invoices/new");
  });
});
