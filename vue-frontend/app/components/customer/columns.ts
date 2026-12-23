import type { ColumnDef } from "@tanstack/vue-table";
import type { CustomerDto } from "~/api-client";

const CustomerTableColumnHeader = (text: string) =>
  h("div", { class: "text-bold" }, text);

const CustomerTableCell = (text: string) => h("div", {}, text);

export const customerTableColumns: ColumnDef<CustomerDto>[] = [
  {
    accessorKey: "name",
    header: () => CustomerTableColumnHeader("Name"),
    cell: ({ row }) => CustomerTableCell(row.getValue("name")),
  },
  {
    accessorKey: "email",
    header: () => CustomerTableColumnHeader("Email"),
    cell: ({ row }) => CustomerTableCell(row.getValue("email")),
  },
  {
    accessorKey: "phone",
    header: () => CustomerTableColumnHeader("Phone"),
    cell: ({ row }) => CustomerTableCell(row.getValue("phone")),
  },
  {
    accessorKey: "address",
    header: () => CustomerTableColumnHeader("Address"),
    cell: ({ row }) => CustomerTableCell(row.getValue("address")),
  },
];
