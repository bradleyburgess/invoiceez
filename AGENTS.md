# AGENTS.md

InvoiceEZ is a monorepo invoicing app: a .NET 10 API (`backend/`) and a Nuxt 4 SPA (`vue-frontend/`), backed by PostgreSQL 18 and deployed as two containers behind Caddy.

## Layout

- `backend/Api/` — ASP.NET controllers, DTOs, auth, Swagger, request mapping.
- `backend/Logic/` — domain models, EF Core `AppDbContext`, migrations, services (PDF generation, validations, `Result` helper).
- `backend/Api.Tests/`, `backend/Logic.Tests/` — xUnit tests.
- `vue-frontend/app/` — pages, components, composables, middleware, Zod schemas (`lib/schemas.ts`), axios client.
- `vue-frontend/app/api-client/` — **generated** TypeScript axios client from the backend OpenAPI spec; do not edit by hand.
- `vue-frontend/tests/` — Vitest unit/nuxt tests and Playwright e2e tests (with mocked API).
- `.github/workflows/` — `backend.yml`, `frontend.yml` (path-filtered CI), `build-and-publish.yml` (release image build).
- `compose.yml` — production compose; `compose.dev.yml` / `compose.staging.yml` for dev/staging.

## Commands

Backend (run from `backend/`):

```bash
dotnet restore Invoiceez.slnx --locked-mode
dotnet build Invoiceez.slnx -c Release --no-restore
dotnet test Invoiceez.slnx -c Release --no-build
dotnet format Invoiceez.slnx --verify-no-changes --no-restore
dotnet list Invoiceez.slnx package --vulnerable --include-transitive
dotnet ef database update --project Logic --startup-project Api   # apply migrations
```

Frontend (run from `vue-frontend/`, Node 26, npm):

```bash
npm ci
npm run lint
npm run typecheck
npm test                 # Vitest unit + nuxt projects
npm run test:e2e         # Playwright
npm run test:all         # full CI suite incl. build + generate
```

Regenerate the frontend API client while the backend runs locally on port 5000:

```bash
npm run generate-client
```

## Conventions

- **Backend**: central package management (`Directory.Packages.props`) with lock files (`packages.lock.json`); restore with `--locked-mode`. Warnings are errors for vulnerable NuGet packages. Keep `dotnet format` clean.
- **API shape**: controllers return `ApiResponse<T>` (`Ok`/`Fail` with `ApiResponseCode`); endpoints are `[Authorize]` and scope data to the authenticated user via `IUserContextService`. Add `[SwaggerOperation(OperationId = "...")]` to actions so the generated frontend client stays meaningful. Map entities/DTOs in `Api/Extensions/Mapping`.
- **Database**: use EF Core migrations in `Logic/Migrations`; the API runs `Database.Migrate()` at startup.
- **Frontend**: Nuxt UI components + Tailwind; forms use Zod schemas from `app/lib/schemas.ts`; use composables (`useApi`, `useAuth`, etc.) rather than ad-hoc axios calls. Auth is handled by middleware and the `autoRefreshAuth.client.ts` plugin.
- **Tests**: add backend xUnit tests for logic/API behavior and frontend Vitest tests under `tests/unit` or `tests/nuxt`; update Playwright specs under `tests/e2e` for user-facing flows. Mock API responses in e2e via `tests/e2e/support/mockApi.ts`.
- **Commits**: short imperative or conventional-style messages (e.g. `feat(frontend): ...`, `fix(backend): ...`, `chore(...)`); release commits use `v. x.y.z`.
- **Changelog**: keep `CHANGELOG.md` in Keep a Changelog format; add entries under `Added` / `Changed` / `Fixed` / `Updated` / `Security`.

## Release

1. Add a `## [x.y.z] - YYYY/MM/DD` section to `CHANGELOG.md`.
2. Bump `version` in `vue-frontend/package.json` (and sync `vue-frontend/package-lock.json`; this value is the app version shown in the footer via `nuxt.config.ts`).
3. Commit the changes with message `v. x.y.z` (typically only `CHANGELOG.md` and `vue-frontend/package.json`).
4. Create a lightweight tag on that commit: `git tag vX.Y.Z`.
5. Push the commit and tag: `git push origin main && git push origin vX.Y.Z`.

Pushing a `v*.*.*` tag triggers `.github/workflows/build-and-publish.yml`, which builds multi-arch images and publishes them to GHCR as `ghcr.io/bradleyburgess/invoiceez_backend` and `ghcr.io/bradleyburgess/invoiceez_frontend` (semver tags such as `X.Y.Z` and `X.Y`).
