import { expect, test } from "@playwright/test";
import { mockApi } from "./support/mockApi";

test("successful login reaches the dashboard", async ({ page }) => {
  await mockApi(page, { authenticated: false });
  await page.goto("/auth/login");

  await page.getByLabel("Email").fill("tester@example.test");
  await page.getByLabel("Password").fill("correct-password");
  await page.getByRole("button", { name: "Login" }).click();

  await expect(page).toHaveURL(/\/$/);
  await expect(page.getByRole("heading", { name: "Dashboard" })).toBeVisible();
  await expect(page.getByText("Acme Studio")).toBeVisible();
});

test("failed login stays on the page and displays the server error", async ({ page }) => {
  await mockApi(page, { authenticated: false, loginFails: true });
  await page.goto("/auth/login");

  await page.getByLabel("Email").fill("tester@example.test");
  await page.getByLabel("Password").fill("wrong-password");
  await page.getByRole("button", { name: "Login" }).click();

  await expect(page.getByText("Invalid email or password", { exact: true })).toBeVisible();
  await expect(page).toHaveURL(/\/auth\/login/);
});

test("navigation, theme switching, and logout work", async ({ page }) => {
  await mockApi(page, { authenticated: true });
  await page.goto("/");

  await page.getByRole("link", { name: "Invoices", exact: true }).click();
  await expect(page).toHaveURL(/\/invoices$/);
  await expect(page.getByText("INV-1001")).toBeVisible();

  const html = page.locator("html");
  const initialClass = await html.getAttribute("class");
  await page.getByRole("button", { name: /Test User|TU/ }).click();
  await page.getByText(/Dark Mode|Light Mode/).click();
  await expect(html).not.toHaveClass(initialClass ?? "");

  await page.getByRole("button", { name: /Test User|TU/ }).click();
  await page.getByText("Log out").click();
  await expect(page).toHaveURL(/\/auth\/login/);
});
