import { expect, test } from "@playwright/test";
import { CUSTOMER_ONE_ID } from "../fixtures/customers";
import { mockApi } from "./support/mockApi";

test("navigates to customers and searches the table", async ({ page }) => {
  await mockApi(page, { authenticated: true });
  await page.goto("/");

  await page.getByRole("link", { name: "Customers", exact: true }).click();
  await expect(page).toHaveURL(/\/customers$/);
  await expect(page.getByRole("heading", { name: "Your Customers" })).toBeVisible();
  await expect(page.getByText("Alice Customer")).toBeVisible();
  await expect(page.getByText("Bob Buyer")).toBeVisible();

  const search = page.getByPlaceholder("Search...");
  await search.fill("Bob Buyer");
  await expect(page.getByText("Alice Customer")).toHaveCount(0);
  await expect(page.getByText("Bob Buyer")).toBeVisible();

  await search.clear();
  await expect(page.getByText("Alice Customer")).toBeVisible();
});

test("creates a customer", async ({ page }) => {
  await mockApi(page, { authenticated: true });
  await page.goto("/customers");

  await page.getByRole("link", { name: "New", exact: true }).click();
  await page.getByLabel("Name").fill("Carol Client");
  await page.getByLabel("Address").fill("30 Client Close");
  await page.getByLabel("Email").fill("carol@example.test");
  await page.getByLabel("Phone").fill("555-0301");
  await page.getByRole("button", { name: "Save" }).click();

  await expect(page).toHaveURL(/\/customers\/55555555-5555-4555-8555-555555555555$/);
  await expect(page.getByLabel("Name")).toHaveValue("Carol Client");
  await expect(page.getByLabel("Name")).toBeDisabled();
  await expect(page.getByLabel("Address")).toHaveValue("30 Client Close");
  await expect(page.getByLabel("Email")).toHaveValue("carol@example.test");
  await expect(page.getByLabel("Phone")).toHaveValue("555-0301");
});

test("edits an existing customer", async ({ page }) => {
  await mockApi(page, { authenticated: true });
  await page.goto(`/customers/${CUSTOMER_ONE_ID}`);

  await expect(page.getByLabel("Phone")).toBeDisabled();
  await page.getByRole("button", { name: "Edit Customer" }).click();
  await page.getByLabel("Phone").fill("555-9999");
  await page.getByLabel("Address").fill("99 Updated Road");
  await page.getByRole("button", { name: "Save" }).click();

  await expect(page.getByLabel("Phone")).toHaveValue("555-9999");
  await expect(page.getByLabel("Address")).toHaveValue("99 Updated Road");
  await expect(page.getByLabel("Phone")).toBeDisabled();
});

test("deletes a customer only after confirmation", async ({ page }) => {
  await mockApi(page, { authenticated: true });
  await page.goto(`/customers/${CUSTOMER_ONE_ID}`);

  await page.getByRole("button", { name: "Delete Customer" }).click();
  const dialog = page.getByRole("dialog");
  await dialog.getByRole("button", { name: "Cancel" }).click();
  await expect(page).toHaveURL(new RegExp(`/customers/${CUSTOMER_ONE_ID}$`));

  await page.getByRole("button", { name: "Delete Customer" }).click();
  await page.getByRole("dialog").getByRole("button", { name: "Delete" }).click();

  await expect(page).toHaveURL(/\/customers$/);
  await expect(page.getByText("Alice Customer")).toHaveCount(0);
  await expect(page.getByText("Bob Buyer")).toBeVisible();
});

test("shows the empty state when there are no customers", async ({ page }) => {
  await mockApi(page, { authenticated: true, customers: [] });
  await page.goto("/customers");

  await expect(page.getByText("You do not have any customers yet.")).toBeVisible();
  await expect(page.getByRole("link", { name: "Add a customer" })).toHaveAttribute("href", "/customers/new");
});
