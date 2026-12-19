# PLAN.md — SyriaShop Roadmap & Development Status

> Living project roadmap and progress tracker.
> Updated after significant development tasks.
> Completed work must reflect actual implementation and human verification.
>
> This file tracks project progress. It is not a replacement for detailed feature requirements or implementation plans.

---

## Project Status

**Project:** SyriaShop

**Current Phase:** Phase 4 — Cart & Orders (implementation/review fixes; acceptance pending)

**Current Focus:** Testcontainers-based integration test isolation on `test/testcontainers-sqlserver`; authentication hardening is completed and merged.

**Next Step:** Obtain human review of the Testcontainers isolation branch, then proceed to the React frontend.

**Development Status:** In Progress

---

## Status Definitions

| Status                | Meaning                                                |
| --------------------- | ------------------------------------------------------ |
| Not Started           | Work has not started.                                  |
| In Progress           | Implementation is currently underway.                  |
| Implemented           | Code is present; verification is reported separately. |
| Verified              | Explicitly listed checks passed in a named scope.      |
| Awaiting Human Review | Implementation is ready but human approval is pending. |
| Accepted              | Human review is complete and the work is approved.     |

### Checklist Rules

- `[ ]` means the task is not yet confirmed as complete.
- `[x]` means the human has confirmed the task is complete.
- AI agents may report implementation progress but must not mark tasks complete without human confirmation.
- Implementation completion and human approval are separate states.
- Never remove completed historical tasks.
- Update this file after significant work, not after every minor code change.

---

# Phase 0 — Foundation & Rules

**Status:** Completed

- [x] `.gitignore` configured.
- [x] Git repository initialized.
- [x] `main` branch established.
- [x] Solution structured using Clean Architecture (`src/` and `tests/`).
- [x] Initial solution builds with zero errors and warnings.
- [x] `AGENTS.md` created with AI development rules.
- [x] `README.md` created.
- [x] Repository published to GitHub: <https://github.com/Anasoklah/SyriaShop>
- [x] SSH deploy key configured for GitHub access.

---

# Phase 1 — Core Infrastructure & Stack

**Status:** Completed

### Database

- [x] EF Core `AppDbContext` configured.
- [x] SQL Server configured.
- [x] `ConnectionStrings__Default` configured through local environment variables.
- [x] `dotnet-ef` tooling configured.
- [x] Initial migration created and applied to `SyriaShopDb`.
- [x] Design-time DbContext factory implemented.

### API Infrastructure

- [x] Global exception handling.
- [x] Standardized HTTP error responses using ASP.NET Core ProblemDetails.
- [x] Health check endpoint (`/health`).
- [x] Database connectivity health probe.
- [x] OpenAPI document information configured through a document transformer.
- [x] Scalar API reference UI configured for Development (`/scalar/v1`).

### Logging

- [x] Structured logging configured.
- [x] JSON logging formatter in production.
- [x] Human-readable logging in development.
- [x] Logging implemented using BCL functionality without additional packages.

### Initial Testing

- [x] Unit tests for `EnvFileLoader`.
- [x] Six initial tests passing.

---

# Phase 2 — Product Catalog

**Status:** Completed

### Categories

- [x] Category domain entity.
- [x] Category CRUD operations.
- [x] Admin authorization for category management.

### Products

- [x] Product domain entity.
- [x] Product CRUD operations.
- [x] Admin authorization for product management.

### Product Listing

- [x] Product search.
- [x] Filtering.
- [x] Sorting.
- [x] Pagination.

### Development Data

- [x] Sample data seeding for local development.

### Testing

- [x] Domain unit tests.
- [x] API integration tests.
- [x] 29 unit tests passing.
- [x] 14 integration tests passing.

---

# Phase 3 — Identity & Authentication

**Status:** Completed — implemented, hardened, and merged; human accepted 2026-12-19

**Branches:** `feat/auth-jwt` (original implementation); `fix/auth-hardening` (security fixes)

### Authentication

- [x] User registration.
- [x] User login.
- [x] JWT access token generation.
- [x] Access token lifetime configured to approximately 15 minutes.
- [x] Refresh token lifetime configured to 7 days.
- [x] Refresh token rotation.
- [x] Refresh tokens stored in the database.

### Authorization

- [x] `Admin` role.
- [x] `Customer` role.
- [x] Environment-driven initial account seeding.
- [x] Admin-only protection for catalog write operations.
- [x] Generic authentication failure responses.
- [x] Customer-specific authorization to be implemented with Phase 4.

### API Endpoints

- [x] `POST /api/auth/register`
- [x] `POST /api/auth/login`
- [x] `POST /api/auth/refresh`

### Testing

- [x] Access token generator unit tests.
- [x] Authentication integration tests.
- [x] Authorization role-gate matrix tests.
- [x] 32 unit tests passing.
- [x] 24 integration tests passing.
- [x] 56 tests passing in total.

### Authentication Hardening — 2026-12-18

**Status:** Completed — implemented, merged to `main` via PR #4, and accepted by the human on 2026-12-19.

| Fix | Implementation | Verification |
| --- | --- | --- |
| Refresh-token hashing | Generate 32 random bytes; return the raw token only to the caller; persist SHA-256 hex digests in existing `Token` and `ReplacedByToken` columns. Hash incoming refresh tokens before lookup; preserve transactional rotation and reuse revocation. | Registration/login storage, stored-hash rejection, rotation/reuse, and null/blank input cases passed in the auth suite. |
| Login lockout | Enable failed-password lockout: 5 failed attempts, 15-minute lockout, allowed for new users; retain generic authentication errors and reset failed attempts on successful login. | Threshold, duration, generic failures, blocked valid credentials during lockout, and successful-login reset cases passed. |
| Logout | Add authorized `POST /api/auth/logout`, return 204, derive the caller only from a non-empty GUID `sub`, and persist revocation of all caller refresh sessions without accepting a user ID. Preserve JWT claims without inbound mapping. | Anonymous and missing/invalid/empty subject rejection, all-caller-session revocation, other-user isolation, persistence, and OpenAPI protection checks passed. |

**Verification on the Windows working tree (2026-12-18):**

- `dotnet build SyriaShop.slnx --nologo -v minimal`: passed; 0 warnings, 0 errors (exit 0).
- `dotnet test SyriaShop.slnx --nologo -v minimal`: unit 91/91 passed; integration 86/96 passed, 10 failed, none skipped (exit 1).
- All 10 full-suite failures are the existing `CommerceConcurrencyTests` fixture guard: missing `SYRIASHOP_CONCURRENCY_TEST_SERVER_CONNECTION`. Baseline before these changes: unit 91/91; integration 71/81 with the same 10 fixture failures. No all-tests-passing claim is made.
- Superseded on 2026-12-19: with Testcontainers isolation (see Integration Test Isolation below), two consecutive full-suite runs passed — unit 91/91 and integration 97/97 each run, including all 10 concurrency cases.
- Focused `AuthEndpointsTests` + `OpenApiEndpointsTests` run with `--no-build`: 34/34 passed, none failed/skipped (exit 0).
- The interrupted final run had no test exit files and included a SQL timeout; it was not used as final evidence. The complete rerun produced all three exit files and the results above.
- `git diff --check`: passed. Git reports LF-to-CRLF working-copy notices, not compiler warnings.
- Logs and exit files remain in `%TEMP%\SyriaShop-auth-hardening\` (`final-build`, `final-test`, `auth-openapi-test`).

**Security/deployment notes:** No schema change, migration, dependency addition, commit, or push. Existing plaintext refresh tokens will no longer match hashed lookup and require re-login; no plaintext fallback was added. Logout revokes refresh sessions, not already-issued access JWTs (which remain valid until expiry). Existing accounts with `LockoutEnabled=false` are not automatically changed. This run does not establish isolated-database verification for the general endpoint suite or real SQL concurrency coverage. All human-review and final-acceptance checklist items remain unchanged.

### Human Review

- [x] Review authentication implementation.
- [x] Review refresh token lifecycle and security.
- [x] Review authorization implementation.
- [x] Inspect Git diff.
- [x] Approve Phase 3.
- [x] Merge `feat/auth-jwt` through GitHub.

---

# Phase 4 — Cart & Orders

**Status:** Implemented — Awaiting Human Review

**Branch:** `feat/cart-and-orders`

**Notes:** Code and test cases are present. The full migration chain was applied successfully to the explicitly authorized recreated local database. Integration behavior is now verified against the isolated Testcontainers SQL Server (see Integration Test Isolation — 2026-12-19); human acceptance remains pending. Payment status tracking independent from order status still needs a business rule decision. No Phase 4 checklist has been marked accepted by the agent.

### Phase 4 verification record — 2026-12-18

| Area | Implemented | Verified in this repair pass | Human acceptance |
| --- | --- | --- | --- |
| Cart/checkout serialization | Transaction-owned SQL application lock per customer, acquired before cart reads/creation for all cart operations and checkout | Builds; isolated-SQL concurrency cases written, not executed | Pending |
| Order status/cancellation | Original-status concurrency predicate; save successful transition before inventory restoration, within one transaction; conflicts map to 409 | Model/unit checks pass; SQL race cases not executed | Pending |
| Administrative stock overlap | Original Stock is an EF concurrency token; atomic inventory SQL changes invalidate stale tracked product writes | Model check passes; sale/cancellation overlap cases written, not executed | Pending |
| Order text and aggregate | Normalize then validate/store; order creates linked immutable item snapshots and calculates its own total | Order/model unit selection: 42 passed, 0 failed | Pending |
| OpenAPI security | Bearer requirements only on authorized operations; public operations have no requirement | JSON structure and public/customer/admin cases compile; endpoint suite not run | Pending |
| Migration chain | Historical cart migration retained; differential order migration and current snapshot generated | Offline model comparison: no pending changes; all five migrations applied to recreated local SyriaShopDb; history, empty commerce tables, keys, checks and indexes verified | Pending |

**Build:** `dotnet build SyriaShop.slnx --no-restore -v minimal` succeeded with 0 errors. Existing package vulnerability warnings (NU1902/NU1903) and existing CartTests xUnit2013 remain; no packages were changed.

**Executed tests:** Only `OrderTests` and `CommerceModelTests` in the unit project (42 passing cases). Model inspection does not open a SQL connection. This is not a full-suite or integration-test pass.

**Written, not executed:** `CommerceConcurrencyTests` covers two cancellations, cancellation versus administrative confirmation, checkout versus cart mutation in both lock orders, two checkouts, stale administrative stock writes versus sale/cancellation, and rollback after order persistence with zero/one inventory decrement. `OpenApiEndpointsTests` checks JSON/security for public, customer and admin operations. Existing cart/order endpoint tests also still require isolated database verification.

**Isolated SQL test setup:** `CommerceConcurrencyTests` requires the explicitly supplied environment variable `SYRIASHOP_CONCURRENCY_TEST_SERVER_CONNECTION`. It never uses the app's `.env` connection; it replaces the database name with a unique `SyriaShopConcurrencyTests_<guid>`, creates it with `EnsureCreated`, and deletes that test-only database afterwards. Run only against a disposable SQL Server with suitable create/drop permissions. These tests validate the current relational model, not the migration upgrade path. Other existing endpoint fixtures use application configuration and must be redirected to an isolated database before execution.

**Migration provenance and repair:** Commit `357b353d07bd16b2e5661482cdb5fb772a6f21c3` contains `20261109000000_AddCartsAndCartItems`. GitHub currently has only main/auth/scalar branches; this alone cannot establish whether a migration was applied or shared. Anas reported existing cart/order tables and directed that the historical cart migration be treated as applied. Its original `Up` operations are retained. Its old Designer did not compile and the committed snapshot omitted carts, so target metadata was reconstructed from the valid committed snapshot plus the historical cart schema (including the already-created quantity check); only the invalid `DropConstraint` API name in `Down` was corrected to `DropCheckConstraint`.

The uncommitted replacement `20261218142656_AddCartsAndOrderItems` was removed in favor of `20261218151436_AddOrdersFromExistingCart` (+ Designer/current snapshot). The differential migration creates only `Orders`/`OrderItems`, their indexes/FKs and the order-item quantity check. It neither recreates existing carts nor duplicates their quantity check, changes product columns, or renames tables. Status/Stock concurrency predicates need no new SQL columns.

**Authorized local database reset — 2026-12-18:** Anas explicitly approved deleting SyriaShopDb without backup. EF context info and SQL server machine identity confirmed the local target `ANAS-OKLAH\ANAS_O` / `SyriaShopDb`. The old history contained `20261218142656_AddCartsAndOrderItems`. `dotnet ef database drop --force` followed by `dotnet ef database update` succeeded. The new history contains `20261106153852_Initial`, `20261106161530_AddCatalog`, `20261107222433_AddIdentity`, `20261109000000_AddCartsAndCartItems`, and `20261218151436_AddOrdersFromExistingCart` (all EF 10.0.14). Carts, CartItems, Orders and OrderItems exist with zero rows; primary/foreign keys, quantity checks and expected indexes were verified directly. This fresh-database check is not evidence of a non-destructive upgrade of an existing database. Integration tests and human acceptance remain pending. Ordered local commits were subsequently authorized; no push or merge is authorized.

### Integration Test Isolation — 2026-12-19

**Branch:** `test/testcontainers-sqlserver` (created from `main` after human approval).

**Status:** Implemented and verified — Awaiting Human Review.

| Change | Implementation | Verification |
| --- | --- | --- |
| Package | `Testcontainers.MsSql` 4.17.0 added to `SyriaShop.IntegrationTests` only (human-approved). | Restore/build succeeds; no other project references it. |
| Shared container | One `MsSqlContainer` per test assembly, owned by an xUnit collection fixture (`IntegrationTestCollection` / `TestDatabaseFixture`); image `mcr.microsoft.com/mssql/server:2022-CU14-ubuntu-22.04`; 3-minute wait timeout. | Container starts once per run and is disposed at the end; `docker ps -a` shows no leftover containers after the runs. |
| Factory wiring | `CatalogApiFactory` points the host at the container through `ConnectionStrings__Default` and supplies explicit test JWT/seed settings before the host builds; the developer `.env` is bypassed through the new `SYRIASHOP_ENV_FILE` locator override. | `TestDatabaseTests` asserts the host uses `SyriaShopIntegrationTests` and the explicit test seed/JWT configuration. |
| Schema | EF migrations (`Database.MigrateAsync`) run once at fixture startup against the container. | The full five-migration chain applies cleanly; catalog seed data is available to endpoint tests. |
| Concurrency tests | `CommerceConcurrencyTests` uses the shared container; the `SYRIASHOP_CONCURRENCY_TEST_SERVER_CONNECTION` guard is removed; each test still creates and drops a unique `SyriaShopConcurrencyTests_<guid>` database with migrations. | All 10 previously failing concurrency cases pass. |
| Test isolation | All integration test classes run in one xUnit collection, so classes execute sequentially against the shared container. Existing unique-data test patterns are retained; no table reset is needed. | Two consecutive full-suite runs are green. |

**Verification (2026-12-19, Windows working tree):**

- `dotnet build SyriaShop.slnx --no-restore --no-incremental -v minimal`: succeeded; 0 errors; 1 pre-existing warning (`CartTests.cs` xUnit2013); no new warnings.
- Run 1: `dotnet test SyriaShop.slnx --nologo -v minimal` — unit 91/91, integration 97/97, none failed/skipped (exit 0).
- Run 2 (immediately after): unit 91/91, integration 97/97, none failed/skipped (exit 0).
- Developer database `ANAS-OKLAH\ANAS_O` / `SyriaShopDb` was not modified: row counts (users=357, refresh tokens=604, products=150, orders=105) and the latest migration were identical before and after both runs.
- The first run pulled the SQL Server image (about 578 MB compressed); the download on this network took about an hour. Subsequent runs reuse the local image.
- The local SQL Server service remained running; isolation is proven by the factory configuration and the `TestDatabaseTests` assertion rather than by stopping the service.

**Notes:** `CommerceConcurrencyTests` now exercises the migration chain instead of `EnsureCreated`. The `.env` bypass is a test-only locator override (`SYRIASHOP_ENV_FILE`); normal app startup behavior is unchanged. No commit, push, or merge was performed.

**Goal:** Implement the complete shopping and order lifecycle for authenticated customers.

## 4.1 — Shopping Cart

### Domain

- [ ] Define cart business rules.
- [ ] Design Cart domain entity.
- [ ] Design CartItem domain entity.
- [ ] Define cart-product relationships.
- [ ] Define cart quantity validation rules.

### Application

- [ ] Add item to cart.
- [ ] Remove item from cart.
- [ ] Update item quantity.
- [ ] Get current customer's cart.
- [ ] Clear cart when appropriate.

### Infrastructure

- [ ] Configure EF Core cart mappings.
- [ ] Configure database relationships and constraints.
- [ ] Create required migration.

### API

- [ ] Add item endpoint.
- [ ] Remove item endpoint.
- [ ] Update quantity endpoint.
- [ ] Get current cart endpoint.
- [ ] Clear cart endpoint.

### Authorization

- [ ] Customers can access only their own carts.
- [ ] Customers cannot manipulate another customer's cart.

### Testing

- [ ] Cart domain unit tests.
- [ ] Cart application tests.
- [ ] Cart API integration tests.
- [ ] Authorization tests.
- [ ] Invalid quantity and unavailable product tests.

## 4.2 — Checkout & Order Creation

### Domain

- [ ] Design Order domain entity.
- [ ] Design OrderItem domain entity.
- [ ] Define order business invariants.
- [ ] Define order item price snapshot behavior.
- [ ] Define order total calculation rules.

### Application

- [ ] Implement checkout use case.
- [ ] Validate cart contents before checkout.
- [ ] Calculate order totals using server-side product prices.
- [ ] Create order items with price snapshots.
- [ ] Handle cart-to-order conversion.
- [ ] Ensure checkout operations are transactionally consistent.

### Infrastructure

- [ ] Configure Order EF Core mappings.
- [ ] Configure OrderItem EF Core mappings.
- [ ] Configure required database constraints.
- [ ] Create required migration.

### API

- [ ] Implement checkout endpoint.
- [ ] Implement customer's order creation flow.

### Testing

- [ ] Successful checkout.
- [ ] Empty cart checkout.
- [ ] Invalid product checkout.
- [ ] Invalid or unavailable product handling.
- [ ] Price snapshot verification.
- [ ] Order total calculation tests.
- [ ] Transaction failure tests.
- [ ] Relevant concurrency tests.

## 4.3 — Order Management

### Order Lifecycle

- [ ] Implement order status model.
- [ ] Implement allowed state transitions.
- [ ] Implement invalid transition protection.
- [ ] Support cancellation according to approved business rules.

Proposed lifecycle:

```text
Pending → Confirmed → Shipped → Delivered
    |
    +----------------→ Cancelled
```

The allowed cancellation transitions must be explicitly defined before implementation.

### Order Operations

- [ ] Customer can view their own orders.
- [ ] Customer can view individual order details.
- [ ] Admin can view all orders.
- [ ] Admin can manage order statuses.
- [ ] Admin can access individual order details.

### Cash on Delivery

- [ ] Implement Cash on Delivery as the initial payment method.
- [ ] Store the selected payment method in the order.
- [ ] Define payment status independently from order status where required.
- [ ] No external payment gateway in this phase.

### Testing

- [ ] Order domain unit tests.
- [ ] Order state transition tests.
- [ ] Order application tests.
- [ ] Order API integration tests.
- [ ] Customer ownership authorization tests.
- [ ] Admin authorization tests.
- [ ] Cancellation tests.

---

# Phase 5 — Localization (Arabic & English)

**Status:** Not Started

### Culture Management

- [ ] Configure request culture selection using `Accept-Language`.
- [ ] Support Arabic (`ar`).
- [ ] Support English (`en`).
- [ ] Define default culture and fallback behavior.

### Localized Content

- [ ] Define bilingual product content.
- [ ] Define bilingual category content.
- [ ] Update database model where required.
- [ ] Implement localized product responses.
- [ ] Implement localized category responses.

### Error Messages

- [ ] Add resource files for Arabic and English.
- [ ] Localize validation messages.
- [ ] Localize application error messages.
- [ ] Localize API error responses.

### Testing

- [ ] Arabic culture tests.
- [ ] English culture tests.
- [ ] Culture fallback tests.
- [ ] Localized API integration tests.

---

# Phase 6 — Quality Hardening

**Status:** Not Started

### Validation

- [ ] Review existing input validation implementation.
- [ ] Evaluate whether centralized validation is needed.
- [ ] Introduce FluentValidation only if justified and approved.
- [ ] Ensure validation coverage across all relevant inputs.

### Testing

- [ ] Verify integration test coverage for every public endpoint.
- [ ] Add missing integration tests.
- [ ] Complete order state machine unit test coverage.
- [ ] Review authentication and authorization test coverage.
- [ ] Add architecture dependency tests.
- [ ] Verify database constraints and failure scenarios.

### CI

- [ ] Configure GitHub Actions.
- [ ] Restore dependencies.
- [ ] Build the solution.
- [ ] Run unit tests.
- [ ] Run integration tests.
- [ ] Run the workflow on pushes and pull requests.
- [ ] Verify CI results before merging changes.

### Code Quality

- [ ] Review logging and exception handling.
- [ ] Review database query performance.
- [ ] Review asynchronous operations and CancellationToken propagation.
- [ ] Review security-sensitive operations.
- [ ] Remove unnecessary complexity and duplication.

---

# Phase 7 — Packaging & Release

**Status:** Not Started

### Docker

- [ ] Create production-ready Dockerfile.
- [ ] Configure production environment variables.
- [ ] Verify container startup.
- [ ] Verify database connectivity from the container.
- [ ] Validate health checks.

### Documentation

- [ ] Update README with complete setup instructions.
- [ ] Document required environment variables.
- [ ] Document database setup and migrations.
- [ ] Add Scalar API reference screenshots.
- [ ] Document supported API functionality.

### Release Verification

- [ ] Verify clean build.
- [ ] Verify all tests pass.
- [ ] Verify production configuration.
- [ ] Verify no secrets are committed.
- [ ] Review database migration strategy.
- [ ] Perform final security review.
- [ ] Perform final human review.

### Deployment

- [ ] Evaluate hosting options.
- [ ] Select a suitable deployment environment.
- [ ] Deploy the API.
- [ ] Verify production health and API availability.

**Optional:**

- [ ] Deploy to Azure or another suitable hosting provider.

---

# Phase 8 — Future Improvements

**Status:** Not Started

Potential improvements to evaluate after the core shop is complete:

- [ ] Product image upload and storage.
- [ ] Product stock management.
- [ ] Order notifications.
- [ ] Email notifications.
- [ ] Product reviews and ratings.
- [ ] Advanced product filtering.
- [ ] Audit logging for important administrative operations.

These items are not part of the initial delivery scope. They require separate requirements and planning before implementation.

---

## Important Development Rules

1. Complete and review the current phase before starting work on the next phase.
2. Use the Planner agent for significant features and architectural changes.
3. Get human approval for the implementation plan before development.
4. Use the Build agent to implement approved tasks.
5. Use the Reviewer agent for independent code reviews.
6. Fix confirmed findings and rerun relevant tests.
7. Human approval is required before pushing or merging.
8. Never mark work complete based only on an AI agent's statement.
9. Keep this roadmap consistent with the actual implementation.

---

_Last updated: 2026-12-18_
