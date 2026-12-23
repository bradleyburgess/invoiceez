<p align="center">
  <img src="assets/img/invoiceez-logo.png" width="600" />
</p>

# Invoiceez

Invoiceez is a web app for easily generating clean, uncluttered invoices.

> *Current version: v0.6.0*

![License: MIT](https://img.shields.io/github/license/bradleyburgess/invoiceez?color=yellow&style=for-the-badge)

## Features

- create and manage reusable businesses and customers
- create, edit, duplicate, and delete invoices, and download them as PDFs
- keep historical invoice information if you later change a customer or business
- add multiple discounts (fixed and percentage), duplicate items or discounts, and reorder invoice items
- search, sort, and filter invoices, and track payment status
- searchable customer selection when creating or editing an invoice
- formatting / localization for `USD`, `EUR`, and `ZAR` currencies
- user accounts with optional registration, token-based authentication, and password changes that invalidate existing sessions
- light and dark themes

## Tech Stack

- **Backend:** .NET 10, ASP.NET Core, Entity Framework Core, `QuestPDF`, Serilog
- **Database:** PostgreSQL 18
- **Frontend:** Nuxt 4 with Nuxt UI and Tailwind CSS, OpenAPI-generated client

## Roadmap

There is no official roadmap, but some future features include:

- changing invoice templates (potentially with user-supplied templates)
- UI improvements

## Getting Started

This project is designed to work primarily with Docker. A `compose.yml` is
provided which runs the published app images.

### 1. Clone the repo

```bash
mkdir -p ~/Projects
cd ~/Projects
git clone https://github.com/bradleyburgess/invoiceez.git
cd invoiceez
```

### 2. Configure `.env`

Copy the sample `.env.example` and configure the appropriate variables.

```bash
cp .env.example .env
nano .env
```

| Variable | Description |
| --- | --- |
| `AppSettings__AllowRegistration` | Set to `true` to allow new users to register |
| `POSTGRES_USER` / `POSTGRES_PASSWORD` / `POSTGRES_DB` | Postgres credentials and database created by the database container |
| `ConnectionStrings__DefaultConnection` | Connection string for the API; use `invoiceez_postgres` as the host when running with Compose |
| `Jwt__Key` | Long random secret used to sign access tokens |
| `NUXT_API_BASE_URL` | API base URL baked into frontend builds (`/` when served behind the reverse proxy) |
| `DOCKER_NETWORK` | Name of the external Docker network shared by the containers |

### 3. Create the network and run containers

The containers share an external Docker network; create it before starting the stack.

```bash
docker network create invoiceez_network
docker compose up -d
```

Make sure the created network name matches `DOCKER_NETWORK` in your `.env`.

### 4. Add a reverse proxy

You will notice that, while there is a separate frontend and backend, the
project is structured as a monorepo. This was intentional, as to allow for
serving the project on the same server, thereby eliminating the need for CORS.
We will, however, need a reverse proxy to proxy requests to `/api` to the
backend. We have provided a sample `Caddyfile`; simply change the domain
configuration and run a Caddy instance, ensuring it uses the same network.

## Development

### Backend

Requires the .NET 10 SDK and Docker (for the development database and integration tests).

```bash
docker compose -f compose.dev.yml up -d
cd backend
dotnet restore Invoiceez.slnx --locked-mode
dotnet run --project Api
```

The API listens on `http://localhost:5000` and applies EF Core migrations at startup.

From `backend/`, run the build, tests, and formatting checks with:

```bash
dotnet build Invoiceez.slnx -c Release --no-restore
dotnet test Invoiceez.slnx -c Release --no-build
dotnet format Invoiceez.slnx --verify-no-changes --no-restore
```

### Frontend

Requires Node 26.

```bash
cd vue-frontend
npm ci
npm run dev
```

The dev server runs on `http://localhost:3000` and targets the API at
`http://localhost:5000` by default. From `vue-frontend/`, run:

```bash
npm run lint
npm run typecheck
npm test
npm run test:e2e
```

Install Playwright browsers once with `npx playwright install chromium` before
running the end-to-end tests. Regenerate the TypeScript API client while the
backend is running locally on port 5000 with `npm run generate-client`.
