# Changelog

All notable changes to InvoiceEZ will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.6.0] - 2026/12/23

### Added
- Add customer management pages and API endpoints
- Add account password change flow with session invalidation
- Make the invoice customer dropdown searchable
- Add PostgreSQL integration tests and expanded backend test coverage
- Add frontend UI regression test baseline

### Changed
- Migrate frontend UI from `shadcn-vue` to Nuxt UI
- Migrate forms from vee-validate to Nuxt UI and Zod 4
- Use a two-column desktop layout for the invoice form
- Update frontend dependencies and Node 26 build
- Upgrade backend packages and add build guardrails

### Fixed
- Navigate to the business page after creating a business
- Separate form submission loading state from page loading
- Prevent invoice form textareas from being resized
- Compact invoice form action buttons on desktop
- Center dashboard button content
- Show password requirements below the new password input

## [0.5.0] - 2026/02/20
### Added
- Add drag-and-drop reordering of invoice items

## [0.4.1] - 2026/02/20
- Crash fix attempts

## [0.4.0] - 2026/02/20

### Added
- Add Serilog logging

## [0.3.0] - 2026/02/19

### Fixed
- allow invoice item quantity to be a decimal

### Updated
- Updated to .NET 10
- Update backend dependencies

## [0.2.2] - 2025/11/01

### Fixed
- add full `icu-libs` and `icu-data-full` to container

## [0.2.1] - 2025/11/01

### Fixed
- culture invariance bug

## [0.2.0] - 2025-10-26

### Added
- Feature: Duplicate invoice items and discounts
- Feature: Duplicate invoice

### Changed
- Light refactoring

## [0.1.3] - 2025-10-26

### Added
- Version number in footer

### Changed
- Invoice list now in table format with date ordering and filtering

## [0.1.2] - 2025-10-24

### Fixed
- Environment variable injection

## [0.1.1] - 2025-10-24

### Fixed
- GitHub Actions workflow `dockerfile` locations

## [0.1.0] - 2025-10-24

### Added
- Initial project setup with Nuxt.js frontend and .NET backend structure
- Basic invoice management system
  - CRUD operations for `Business`, `Invoice` and `Customer`
  - Generating PDF invoices
- User authentication and authorization
- Database schema and migrations
- API endpoints for CRUD operations
- Frontend components and routing
- Development environment configuration
- Core dependencies installation
- Basic documentation

### Security
- Basic security measures implemented
- Authentication middleware
- Input validation
