import type { Page, Route } from "@playwright/test";
import type { CustomerDto } from "~/api-client";
import { businessOne } from "../../fixtures/businesses";
import { customerOne, customerTwo } from "../../fixtures/customers";
import { invoiceOne, invoiceSummaries } from "../../fixtures/invoices";

type MockState = {
  authenticated: boolean;
  loginFails: boolean;
  customers: CustomerDto[];
};

export const user = {
  id: "user-1",
  email: "tester@example.test",
  firstName: "Test",
  lastName: "User",
};

const futureExpiry = "2099-01-01T00:00:00.000Z";

function ok(data: unknown) {
  return { code: "Ok", message: null, formErrors: null, data };
}

function unauthorized() {
  return { code: "Unauthorized", message: "Unauthorized", data: null };
}

async function json(route: Route, body: unknown, status = 200) {
  await route.fulfill({
    status,
    contentType: "application/json",
    headers: {
      "access-control-allow-origin": "http://127.0.0.1:3000",
      "access-control-allow-credentials": "true",
    },
    body: JSON.stringify(body),
  });
}

export async function mockApi(page: Page, options: Partial<MockState> = {}) {
  const state: MockState = {
    authenticated: options.authenticated ?? true,
    loginFails: options.loginFails ?? false,
    customers: [...(options.customers ?? [customerOne, customerTwo])],
  };

  await page.route(
    (url) => url.port === "5000" && url.pathname.startsWith("/api/"),
    async (route) => {
    const request = route.request();
    const url = new URL(request.url());
    const path = url.pathname;
    const method = request.method();

    if (method === "OPTIONS") {
      await route.fulfill({
        status: 204,
        headers: {
          "access-control-allow-origin": "http://127.0.0.1:3000",
          "access-control-allow-credentials": "true",
          "access-control-allow-methods": "GET,POST,PUT,DELETE,OPTIONS",
          "access-control-allow-headers": "content-type,authorization",
        },
      });
      return;
    }

    if (path === "/api/Auth/refresh-token") {
      if (!state.authenticated) return json(route, unauthorized(), 401);
      return json(
        route,
        ok({
          user,
          tokens: { accessToken: "test-token", expiresAtUtc: futureExpiry },
        }),
      );
    }

    if (path === "/api/Auth/check-registration-accepted") {
      return json(route, true);
    }

    if (path === "/api/Auth/login" && method === "POST") {
      if (state.loginFails) {
        return json(route, {
          code: "Unauthorized",
          message: "Invalid email or password",
          data: null,
        });
      }
      state.authenticated = true;
      return json(
        route,
        ok({
          user,
          tokens: { accessToken: "test-token", expiresAtUtc: futureExpiry },
        }),
      );
    }

    if (path === "/api/Auth/register" && method === "POST") {
      state.authenticated = true;
      return json(
        route,
        ok({
          user,
          tokens: { accessToken: "test-token", expiresAtUtc: futureExpiry },
        }),
      );
    }

    if (path === "/api/Auth/logout" && method === "POST") {
      state.authenticated = false;
      return json(route, ok(null));
    }

    if (!state.authenticated) return json(route, unauthorized(), 401);

    if (path === "/api/Businesses" && method === "GET") {
      return json(route, ok({ businesses: [businessOne] }));
    }

    if (path === "/api/Customers" && method === "GET") {
      return json(route, ok(state.customers));
    }

    if (path === "/api/Customers" && method === "POST") {
      const customer: CustomerDto = {
        ...request.postDataJSON(),
        id: "55555555-5555-4555-8555-555555555555",
      };
      state.customers.push(customer);
      return json(route, ok(customer), 201);
    }

    const customerMatch = path.match(/^\/api\/Customers\/([^/]+)$/);
    if (customerMatch) {
      const customerId = customerMatch[1];
      const customerIndex = state.customers.findIndex((customer) => customer.id === customerId);

      if (method === "GET") {
        if (customerIndex === -1) {
          return json(route, { code: "NotFound", message: "Customer not found", data: null }, 404);
        }
        return json(route, ok(state.customers[customerIndex]));
      }

      if (method === "PUT") {
        if (customerIndex === -1) {
          return json(route, { code: "NotFound", message: "Customer not found", data: null }, 404);
        }
        const customer: CustomerDto = {
          ...request.postDataJSON(),
          id: customerId,
        };
        state.customers[customerIndex] = customer;
        return json(route, ok(customer));
      }

      if (method === "DELETE") {
        if (customerIndex === -1) {
          return json(route, { code: "NotFound", message: "Customer not found", data: null }, 404);
        }
        state.customers.splice(customerIndex, 1);
        return json(route, ok({}));
      }
    }

    if (path === "/api/Invoices/for-me" && method === "GET") {
      return json(route, ok({ invoices: invoiceSummaries }));
    }

    if (path === "/api/Invoices/validate-invoice-number") {
      return json(route, ok(true));
    }

    if (path === "/api/Invoices/generate-invoice-number") {
      return json(route, ok("INV-9999"));
    }

    if (path.match(/^\/api\/Invoices\/[^/]+$/) && method === "GET") {
      return json(route, ok(invoiceOne));
    }

    if (path.match(/^\/api\/Businesses\/[^/]+$/) && method === "GET") {
      return json(route, ok(businessOne));
    }

    return json(route, ok({}));
    },
  );
}
