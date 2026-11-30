# Sweet Cream & Grill

Online ordering system for a restaurant serving burgers, pizzas, wraps, desserts, milkshakes and more. The solution will include a customer-facing ordering website and an administrative portal, built as a modular monolith with a Clean Architecture backend and an Angular frontend in a single repository.

- **Business name:** Sweet Cream & Grill
- **Reference website:** https://order.toasttab.com/online/sweets-town-1108-high-road (inspiration only; this is an independent system)
- **Status:** core backend implemented through Step 15; deployment and runtime verification pending. See the [implementation roadmap](docs/IMPLEMENTATION.md) and [operator/tracking contract](docs/API-STANDARDS.md#step-15-operator-and-tracking-contract).

Order notifications use `/hubs/orders` and the ASP.NET Core shared framework. Deploy behind HTTPS with explicit trusted browser origins and reverse-proxy WebSocket upgrade/long-poll support. Disable query-string, Authorization, cookie and hub-argument logging at every proxy. Keep the deployment single-instance until SignalR scale-out is designed. `Notifications` settings: `PollSeconds` (5), `BatchSize` (25), `MaxAttempts` (8), `KeepAliveSeconds` (10), `ClientTimeoutSeconds` (30), `MaxMessageBytes` (4096). Monitor dispatcher failures and refund reconciliation. No frontend packages are needed for the backend build.

## Technology Stack

**Administration:** sign in at `/admin/login` with an authorized development operator. `/admin/orders` opens the live queue; `/admin/orders/history` opens searchable history. Admin-only destinations include payments, restaurant settings, opening hours, delivery zones and users. Catalogue navigation remains incomplete. No demo credentials are included. See the [implementation and verification status](docs/IMPLEMENTATION.md) before exercising operational actions. Never use live payments for verification.

**Customer order tracking (Step 20):** `/orders/:id` reopens a receipt with the owning account or the original authorized guest browser. `/account/orders` lists signed-in customer orders. Live tracking requires HTTPS and the `/hubs/orders` proxy with long polling enabled. Keep HTTP authorization, cookies, tracking tickets, payment secrets and hub arguments out of logs. Order numbers do not grant access. Customer confirmation, history and tracking compile in production; real order transitions, sandbox recovery, guest expiry and responsive browser checks still require isolated development sign-off.

### Stripe sandbox setup (Step 14)

**Customer UI (Step 19):** start the existing API + Angular profile over HTTPS. Open `/menu`, review `/cart`, save fulfillment, accept any changed prices and request a quotation at `/checkout`. Register/sign in or continue as a guest if permitted. An order submission is explicit; a pending card order continues on `/orders/:id`. Refresh that canonical URL to check backend status. Do not retry by placing another order. Full-page reload before receiving an order ID loses the in-memory idempotency body/key; no guest pending-order discovery endpoint was identified. Check with the restaurant if the outcome is unknown. A cookie alone is not a searchable order reference.

The client uses `@stripe/stripe-js` with a server-issued sandbox session. Enable restaurant online payments and the existing Stripe test gateway, configure test keys and signed webhooks outside source control, and disable query-string logging on the frontend host and reverse proxy. The public API does not expose a saved-address list, guaranteed fulfillment slots or dynamic cart quantity limits. Authentication email verification and password recovery are not implemented by these screens. Current-time public product details/customization validation may still block adding a scheduled-only item when closed; the cart can request a future time but does not bypass catalogue validation. Historical development restaurant information is not verified production information. Manual checkout and Stripe sign-off remain outstanding; automated tests were excluded from Step 19.

Use only an isolated migrated development database, sandbox credentials from Stripe Dashboard, and a provisioned restaurant with online payments enabled. Stripe defaults off; cash does not require credentials. GBP card only; default session 15 minutes (`Stripe:PaymentSessionExpirationMinutes`), per-request timeout 15 seconds (`Stripe:RequestTimeoutSeconds`). Configure a **snapshot** event destination for the SDK API version `2025-03-31.basil`.

```powershell
dotnet user-secrets set "Stripe:SecretKey" "<sandbox-secret-key>" --project src/SweetCreamAndGrill.API
dotnet user-secrets set "Stripe:PublishableKey" "<sandbox-publishable-key>" --project src/SweetCreamAndGrill.API
dotnet user-secrets set "Stripe:WebhookSecret" "<sandbox-endpoint-signing-secret>" --project src/SweetCreamAndGrill.API
dotnet user-secrets set "Stripe:Enabled" "true" --project src/SweetCreamAndGrill.API
```

For local forwarding, install the official Stripe CLI manually using Stripe's OS-specific installation guide, run `stripe login` against a sandbox, then `stripe listen --forward-to https://localhost:<api-port>/api/v1/payments/webhooks/stripe`. Use **that listener's** signing secret for local requests, not a Dashboard endpoint's secret. Use the official Stripe testing guide's success, decline and 3DS scenarios in a sandbox Payment Element harness. Confirm that only verified capture submits the order, a decline reuses the intent, replay does not duplicate redemption, and a confirmed cancellation unlocks the cart. Request partial and remaining refunds using distinct admin keys; replay each request and compare local totals with the sandbox Dashboard. Never test using real card details. No Angular client or live integration is enabled by this step.

Cash checkout is documented in the [checkout API guide](docs/API-STANDARDS.md#checkout-and-customer-orders-v1). Review migrations and configure HTTPS, JWT authentication, persistent protected ASP.NET Core Data Protection keys (shared across replicas), restaurant settings, hours and catalogue before deployment. `Checkout:QuoteMinutes` defaults to 5 (1–15), `Checkout:GuestAccessDays` to 30 (1–365), and `Checkout:OrderPrefix` to `SCG` (1–16 ASCII alphanumeric characters). Do not use a production or shared database to verify placement.

Delivery coverage and prices are not seeded. After reviewing and deploying the migrations and provisioning a restaurant, an administrator must configure zones, postcode coverage and active charges. See the [delivery API guide](docs/API-STANDARDS.md#delivery-v1) and [verification status](docs/IMPLEMENTATION.md#step-12--delivery-zones-and-postcode-validation).

- .NET 10 (LTS), C#, ASP.NET Core Web API (controllers)
- Clean Architecture
- Angular 22 (standalone components, strict TypeScript, SCSS, routing, zoneless), TypeScript 6
- xUnit (.NET tests), Vitest (Angular tests)
- Planned: SQL Server and Entity Framework Core (not yet configured)

## Prerequisites

- .NET SDK 10.0.x
- Node.js (version supported by Angular 22) and npm
- Visual Studio 2026 (optional, with the JavaScript/TypeScript workload for `.esproj` support)

## Solution Structure

```
sweetcreamandgrill.slnx
src/
  SweetCreamAndGrill.Domain/          Core domain (no dependencies)
  SweetCreamAndGrill.Application/     Use cases, DTOs, interfaces (-> Domain)
  SweetCreamAndGrill.Infrastructure/  Persistence, services, integrations (-> Application, Domain)
  SweetCreamAndGrill.API/             ASP.NET Core Web API (-> Application, Infrastructure)
  SweetCreamAndGrill.Client/          Angular application (customer site + admin portal)
tests/
  SweetCreamAndGrill.UnitTests/       xUnit (-> Domain, Application)
  SweetCreamAndGrill.IntegrationTests/ xUnit (-> API)
```

## Backend

Build:

```
dotnet restore
dotnet build sweetcreamandgrill.slnx
```

Run the Web API:

```
dotnet run --project src/SweetCreamAndGrill.API --launch-profile https
```

- HTTPS: https://localhost:7170
- HTTP: http://localhost:5057
- OpenAPI document (Development): https://localhost:7170/openapi/v1.json

### Authentication setup (Step 6, migration pending)

Set `ConnectionStrings:DefaultConnection` and `Jwt:SigningKey` in the API project's User Secrets (`Jwt__SigningKey` in a deployment secret store). Use a locally generated, base64-encoded key of at least 32 cryptographically random bytes. Never commit or log the key. `Jwt:Issuer` and `Jwt:Audience` must match consumers; defaults are `SweetCreamAndGrill` and `SweetCreamAndGrill.API`. Access tokens default to 15 minutes, skew 15 seconds; rotating refresh sessions expire no later than seven days from login. Configure exact HTTPS `Authentication:TrustedOrigins` for browser requests. Swagger (`/swagger`) is development only.

Do not provision until the Identity schema migration has been reviewed and applied to the intended database. Role provisioning is explicit: `dotnet run --project src/SweetCreamAndGrill.API -- --provision-identity=true --confirm-server="<configured server>" --confirm-database="<configured database>"`. For the first administrator only, temporarily set `BootstrapAdmin:Enabled=true`, `Email`, `FirstName`, `LastName`, and `Password` under that same section in a secret store. Disable bootstrap and remove credentials after use. This command does not migrate the database, reset passwords or elevate existing non-admins. Password-only administrator login is blocked outside Development until verified email and MFA are implemented. Invitations, email delivery and password recovery remain open.

Once the migration blocker is resolved and verification is authorized, run just the authentication integration class: `dotnet test tests/SweetCreamAndGrill.IntegrationTests --filter FullyQualifiedName~AuthenticationIntegrationTests --blame-hang-timeout 60s`. It uses the isolated SQL Server fixture, not the application database. Do not run the unfiltered suite for Step 6.

Run tests:

```
dotnet test sweetcreamandgrill.slnx
```

### Restaurant setup (Step 7)

Once the API and administrator authentication are available, provision via `POST /api/v1/admin/restaurant/provision` using a verified name, slug, full address, active flag and any verified contact/branding details. No restaurant ID or opening hours are seeded. Repeating the same slug does not overwrite existing details. Provisioning leaves incoming orders paused. For multiple existing locations, set `Restaurant:Id` explicitly. Configure settings (GBP, a supported zone such as Europe/London, positive preparation time up to `Restaurant:MaxPreparationMinutes`, default limit 1440), save the weekly/special schedule, then explicitly enable acceptance. See [API Standards](docs/API-STANDARDS.md) for request conventions. No SQL or authentication migration is automatically applied.

## Frontend

Open `https://localhost:4200/menu` for the public ordering catalogue (API HTTPS profile on 7170). Products, prices, images and hours come from the API. Available products open a customization dialog; guest and customer basket writes require server validation. Unavailable products remain viewable. No checkout or order placement is implemented in this UI step.

For isolated local demonstration data, follow [Step 16A development seed instructions](docs/DEVELOPMENT-SEED-DATA.md). Inspect the database target before opting in; never use a shared operational database.

Cart configuration keys under `Cart` are `GuestDays` (7), `CustomerDays` (30), `LineQuantity` (20), `Lines` (50) and `TotalQuantity` (100). Review the ordered Step 10 and Step 11 migrations before deploying baskets. See [API standards](docs/API-STANDARDS.md) for CSRF, revision headers and explicit price acknowledgement. Abandoned carts expire lazily; define retention before production.

### Operating the image store

`ImageStorage:RootPath` defaults to `SweetCreamAndGrill/images` under the service account's local application data, outside the application deployment. In production point it at a dedicated persistent volume. Grant the service account read/write/delete, deny other writers, and do not use a symlink, junction, web root or shared application/configuration directory. Keep both the database and volume in coordinated backups. Configure upstream request limits to permit the configured upload maximum plus multipart overhead. Only immutable generated WebP files are served under `ImageStorage:PublicBaseUrl` (default `/api/media`); do not change this prefix without migrating stored references. The Angular `/api` proxy needs no change.

`ImageStorage` in API appsettings controls format allowlisting, byte/pixel limits, encoder quality and bounding boxes. Defaults: 10 MiB input, 25 million decoded pixels, JPEG/PNG/WebP, quality 80; product 1200×1200, thumbnail 400×400, category 800×800, logo 512×512 and banner 1920×800. The local provider supports one shared filesystem, not independent per-instance volumes. Keep SkiaSharp and native binaries patched. Its NuGet manifest declares MIT, which permits commercial use; retain required SkiaSharp and bundled native third-party notices when redistributing.

Install dependencies:

```
cd src/SweetCreamAndGrill.Client
npm install
```

Run the development server (http://localhost:4200, `/api` requests are proxied to https://localhost:7170):

```
npm start
```

Build:

```
npm run build
```

Run tests:

```
npm test -- --watch=false
```

> On Windows PowerShell with a restricted execution policy, use `npm.cmd` instead of `npm`.

## Documentation

- [Requirements](docs/REQUIREMENTS.md)
- [Architecture](docs/ARCHITECTURE.md)
- [Database Design](docs/DATABASE.md)
- [API Standards](docs/API-STANDARDS.md)
- [Coding Standards](docs/CODING-STANDARDS.md)
- [Implementation Roadmap and Progress](docs/IMPLEMENTATION.md)
- [GitHub Copilot Instructions](.github/copilot-instructions.md)
