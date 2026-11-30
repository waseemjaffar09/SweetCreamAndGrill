# Architecture — Sweet Cream & Grill

## 1. Architecture Style

The application is a **modular monolith** based on **Clean Architecture**. A single deployable ASP.NET Core API serves a single Angular application. Business functionality is organized by feature (for example Menu, Ordering, Delivery, Payments, Promotions) inside each layer, so that modules stay cohesive without being split into separate services.

## 2. Solution Projects

**Step 24I — proposed footer persistence (awaiting approval).** `RestaurantSettings` has typed operational fields and an EF rowversion, not a general configuration store. Proposed SQL change: add nullable `FooterConfigurationJson nvarchar(max)` to `[restaurant].[RestaurantSettings]`, constrained to NULL or valid JSON. NULL means use safe presentation defaults; no backfill or reseed. Limit serialized size and link count in the application. Persist one typed footer document atomically through the existing restaurant repository and check the existing settings version. Concurrent changes to operational settings or footer content must produce a conflict rather than overwrite either. A downgrade would discard saved footer configuration; export it before rollback.

Proposed API: anonymous `GET /api/v1/restaurant/footer` projects published, visible content and enabled links only, with no private settings or write version. `GET` and `PUT /api/v1/admin/restaurant/footer` require `ManageRestaurant`; use existing request protections and validate the admin DTO before writing. Accept bounded plain-text fields, booleans and ordered links; allow only absolute HTTPS links without credentials or allowlisted customer routes. Do not accept markup, script, arbitrary CSS, admin destinations or token-bearing guest tracking URLs. Do not construct the public response by serializing the settings entity. Name, logo, address, contact, calendar and availability remain owned by existing restaurant resources. This proposal is not an implemented API or migration.

**Step 23 operational client.** The guarded operator shell provides `/admin/orders`, history and private historical detail. The board and detail reread REST on deduplicated hub notifications, reconnect, manual refresh and a 30-second fallback; only SQL-backed reads establish state. Discard superseded reads. Operators submit one of the returned `allowedActions` with the displayed version in `If-Match`. Cash confirmation is explicit; completing a cash order does not implicitly acknowledge receipt in this UI. Rejection/cancellation delegates financial consequences to the existing order service. Estimate input is supported on acceptance and dispatch, not as a standalone delay command.

ManagePayments guards the ledger, balance and refund endpoints. A refund request uses a single operation key, a reviewed server balance, reason and explicit confirmation. Read refund states independently of fulfillment; an ambiguous submission is not retried automatically. ManageRestaurant guards profile, branding, settings, hours and zones. Settings/acceptance use the settings version; zone edits use the timestamp revision. Resources without a write precondition use best-effort comparison before editable record replacement, not an atomic concurrency guarantee. Logo/banner posts reuse the image service, immutable URLs under `/api/media` and post-persistence cleanup. Weekly hours replace a whole draft; special periods save separately. UK coverage resolution (full, sector, district, area), charges, minimums and thresholds stay in the server resolver. A postcode preview is not a cart quote.

**Step 15 — restaurant operations.** Only finalized orders enter the live queue. Pending → Accepted → Preparing → ReadyForCollection (collection) or OutForDelivery (delivery) → Completed. Pending may instead be rejected; administrators may cancel Pending or Accepted. AwaitingPayment can enter Pending only through verified payment finalization. Unpaid card cancellation goes through Stripe reconciliation; an ambiguous response leaves the cart/coupon reserved. A racing capture after an operator cancellation request is held for resolution. The aggregate records each transition, actor, time and notes. Terminal orders cannot be reopened.

Operator actions take the restaurant update lock and check the order rowversion. Completion requires full cash receipt or a clean verified card capture. Reject/cancel closes pending cash, flags received cash for manual resolution, or reserves the full remaining refundable card amount after accounting for pending refunds. The predefined refund is committed with the transition, then reconciled via Step 14 outside the transaction. A failed, pending, or interrupted refund remains visible in order details; a payment administrator must follow up. No coupon restoration or customer-initiated cancellation policy is assumed.

Notifications use an SQL outbox, not the hub as a transaction participant. Cash submission and verified card finalization enqueue `NewOrderReceived`; other fulfillment and verified payment changes enqueue versioned notices. A scoped, bounded dispatcher leases committed rows, sends minimal group payloads and backs off on failure. Offline clients do not block orders. SignalR is a single-instance delivery hint, not an audit log or exactly-once transport. A second API instance requires a separately approved scale-out design, not just another dispatcher.

**Step 14 — Stripe card payments.** Checkout uses the existing signed quote, ownership and serializable transaction. Card selection creates immutable snapshots, an `AwaitingPayment` order and one pending Stripe payment; the cart stays locked and the receipt holds coupon capacity. Cash keeps its original submission path. After commit the owner requests the Payment Element session. Only Infrastructure knows Stripe.net. No SQL transaction spans a provider call. Intent and refund creation use the corresponding durable local GUID as the Stripe idempotency key. Uncertain results are not grounds for replacement. Creation without a stored provider ID stops after 23 hours, before Stripe can prune idempotency data; unresolved operations require operator investigation.

Verified webhook delivery and explicit reconciliation retrieve provider state and apply it under the restaurant lock. A valid capture must match amount received, currency, identifiers, sandbox environment and correlation metadata. Capture converts the cart and coupon reservation once. Late or no-longer-fulfillable captures remain recorded as paid with an issue, outside the normal fulfillment queue; an administrator investigates and can refund the verified capture. Definitive provider cancellation releases the cart and coupon. Processing or network uncertainty never releases them. Declines can return to `requires_payment_method`; retry the same intent. There is no autonomous cleanup worker: operators must reconcile expired sessions. Refunds reserve capacity before contacting Stripe; pending is not succeeded. Refunds change payment accounting, not original prices or fulfillment status.

**Checkout (Step 13).** Preview and placement share one evaluation: resolve the active customer or guest basket; validate contact, address, payment settings and the basket's selected fulfillment; evaluate the restaurant calendar, product schedules, customization, promotion, delivery and minimum rules. A saved address is read only through its customer owner. Guest checkout creates neither an account nor a customer profile. No profile or saved address is updated. UK postcode validation does not establish physical address existence.

A protected checkout ticket binds the owner, restaurant, cart/version, normalized address, contact, notes, fulfillment time, payment, promotion and calculated prices to an issue time and expiry. Display the preview before submitting the ticket: submission acknowledges those prices, not client-supplied amounts. A preview is not a reservation. ASAP estimates move with the clock; scheduled estimates use the validated requested instant. Final placement repeats evaluation under a SQL Server serializable transaction and restaurant update lock. The transaction submits the aggregate from Draft to Pending, writes its status history, creates a **Pending** cash payment, redeems any coupon, converts the cart and inserts its receipt. Nothing is marked paid or accepted. Transaction failures roll back together; sequence values may be skipped. No automatic coupon restoration on cancellation or rejection; future online-payment reservation and tax allocation policies remain open.

Order items, variants, modifiers, addresses, contact details, discount and zone data are snapshots. The aggregate's subtotal and total must agree with the quote: food subtotal minus eligible discount plus delivery. No additional VAT is charged; the existing tax column is not an authoritative allocation and is omitted from checkout responses.

**Delivery (Step 12).** `UkPostcode` canonicalizes bounded ASCII input by removing spaces and uppercasing; `sw1a1aa` becomes `SW1A 1AA`. Customer requests require a full postcode. Admin rules use typed canonical components (including London outward codes and the GIR 0AA exception). Syntax does not establish that an address exists or is deliverable; an address lookup provider is a future integration only.

The restaurant-scoped resolver compares whole components, most specific first: full, sector, district, area. RM6 never matches RM60. Only active rules in active zones participate; an inactive rule is **not** an exclusion. Broader active coverage can therefore apply. There are no explicit exclusions. Ambiguous winning coverage or missing pricing fails closed rather than selecting another zone. Changing configuration does not cancel historical orders.

`DeliveryEligibilityService` evaluates coverage independently from current opening hours and uses the restaurant scheduling service for requested times. The zone duration includes preparation: ASAP estimate = now + duration; scheduled estimate = accepted requested time. Neither is guaranteed. `DeliveryPricingService` uses the food subtotal **before discounts** for the maximum of restaurant and zone minimums, and for the inclusive free-delivery threshold. Null threshold disables threshold-based free delivery. Final total = discounted food + configured fee (or zero when the threshold is met); no further VAT or delivery discount. Unknown charges are null, not zero. Collection keeps its existing policy.

Cart quotes re-evaluate the catalogue, promotions and delivery configuration. Acknowledgement binds the displayed calculation to the cart version, delivery destination, requested time and terms. Revalidate at final order placement; neither a quote nor an acknowledgement reserves an order.

| Project | Type | Location |
|---------|------|----------|
| SweetCreamAndGrill.Domain | Class library | `src/` |
| SweetCreamAndGrill.Application | Class library | `src/` |
| SweetCreamAndGrill.Infrastructure | Class library | `src/` |
| SweetCreamAndGrill.API | ASP.NET Core Web API | `src/` |
| SweetCreamAndGrill.Client | Angular application (`.esproj`) | `src/` |
| SweetCreamAndGrill.UnitTests | xUnit | `tests/` |
| SweetCreamAndGrill.IntegrationTests | xUnit | `tests/` |

## 3. Layer Responsibilities

### 3.1 Domain Layer

Responsible for:

- Domain entities.
- Value objects.
- Enumerations.
- Business rules.
- Domain exceptions.

The Domain layer is independent of infrastructure, persistence, and web frameworks. It has no project references and no framework-specific package dependencies.

Folders: `Common`, `Entities`, `Enums`, `ValueObjects`, `Exceptions`.

**Implemented (Step 3):** entities under `Entities/{Restaurants, Menus, Customization, Allergens, Customers, Delivery, Orders, Payments, Promotions}`, `BaseEntity`/`AuditableEntity`, `Money` and `Address` value objects, and a single `DomainException`. Aggregate roots `Order` (items, item modifiers, status history) and `Payment` (refunds) protect their children through controlled methods; other entities reference each other by Guid only. Entities use private setters, constructor validation and explicit UTC timestamps passed in by callers for deterministic tests. No domain events, repositories or persistence attributes are used. Details: [DATABASE.md §7](DATABASE.md#7-implemented-domain-model-step-3).

### 3.2 Application Layer

Responsible for:

- Application use cases.
- Business workflow orchestration.
- DTOs.
- Interfaces (implemented by Infrastructure).
- Validation.
- Application services.

The Application layer depends **only on Domain**. Functionality is organized by business feature under `Features` where practical.

Folders: `Common`, `DTOs`, `Interfaces`, `Features`, `Validators`, `Mappings`.

### 3.3 Infrastructure Layer

Responsible for:

- Entity Framework Core.
- SQL Server persistence.
- Entity configurations.
- Database migrations.
- Identity implementation.
- Payment provider integration (Stripe proposed).
- File and image storage.
- Email and notification services.
- Implementation of Application interfaces.

Infrastructure may depend on **Application and Domain**.

Folders: `Persistence`, `Persistence/Configurations`, `Persistence/Migrations`, `Repositories`, `Services`, `Identity`, `Integrations`.

### 3.4 API Layer

Responsible for:

- REST API controllers.
- Dependency injection composition (composition root).
- Authentication configuration.
- Authorization.
- Middleware.
- Exception handling.
- API documentation (OpenAPI).
- SignalR endpoints (for live order updates).

Controllers must remain lightweight: they receive requests, delegate to Application use cases, and map results to HTTP responses. **Business rules must not be implemented in API controllers.**

Folders: `Controllers`, `Middleware`, `Extensions`, `Filters`, `Configuration`.

### 3.5 Angular Client

**Step 21: administration.** The public login route precedes the single protected admin shell. Existing Identity/JWT and rotated HttpOnly sessions remain authoritative. Admin/Staff use ManageOrders; Admin alone accesses ViewReports, ManageRestaurant, ManageUsers and financial reporting. Client navigation reflects those roles; it does not confer permissions. The dashboard reads bounded SQL aggregates, a ten-row operational page, current availability and advertised methods. A page-scoped notification service consumes the existing authorized restaurant group; deduplicated session-only events and reconnects request debounced REST refreshes, never adjust sales locally. No replay or persistent inbox. No audio until an approved local sound is supplied. Staff creation uses the real registration-shaped staff endpoint, not an invitation. Account state/role changes require confirmation and the backend retains self/last-admin protections. Account timestamps, administrative credential reset and profile edits are not exposed by the user API. Existing production MFA/invitation/recovery gaps remain.

**Step 20: customer tracking.** Checkout still navigates to `/orders/:id`. The page-scoped OrderTrackingStore reads an authorized historical receipt and overlays only the current status, payment state and fulfillment times from `/orders/{id}/status`. The receipt is not a cart: archived items, quantities, original prices and discounts require no catalogue lookup. Pending is not accepted. The timeline branches by order type; cancellation/rejection stops it. No intermediate timestamps or reasons are inferred. Times use the restaurant time zone, or explicitly labelled UTC if unavailable.

Only an authorized active order joins `/hubs/orders` through the existing OrderSignalRService. Customers use header authentication; guests exchange their scoped order cookie for a short-lived tracking ticket sent as a hub method argument. Event IDs are deduplicated; wrong-order and already synchronized versions are ignored. Other events invalidate status instead of mutating the timeline. REST reads are serialized with a trailing refresh and a route generation guard. Reconnection renews the subscription and requests fresh status. Long polling transport avoids query-string bearer credentials. Disconnected active tracking uses a separate 20-second REST fallback with backoff and visibility checks. Terminal fulfillment stops routine updates; pending/processing payment on a terminal order has a bounded follow-up. Manual refresh remains available. No order or payment creation on page entry.

Guarded `/account/orders` queries owner-filtered history with a single optional status, inclusive start/exclusive end and page size. Active view filters each returned page; the API does not provide active-only pagination. Customer details expose payment refund states but no refund ledger, historical timeline, customer-safe cancellation reason, delivery notes or historical product photographs. History rows have no item summaries. Adding those requires extending the owner-authorized read models; administrative APIs are not a fallback. Reorder is deferred: separate cart writes cannot atomically validate and add all receipt lines.

**Step 19: customer ordering.** `/cart` and `/checkout` share the owner-bound `CartStore` with the menu and header. Cart writes use the current quoted revision, publish server snapshots and reconcile failures by reading instead of replaying writes. The customization dialog edits the existing line. Coupons, automatic offers, discounts, minimums and free-delivery progress come from cart pricing. Coverage is not a final charge: the editor checks a cart-specific delivery quote, saves fulfillment and displays the committed basket. Scheduled restaurant-local minutes are round-tripped against the configured zone; ambiguous/nonexistent minutes are rejected. The backend decides eligibility, not the picker.

Customer registration and sign-in reuse AuthService; merge is a server operation. The checkout draft and accepted input are memory-only and scoped to the current owner. Address fields are only sent for delivery. Checkout reviews the actual preview and explicitly submits the same input and quote ID; generation checks and expiry invalidate obsolete previews. Ambiguous submissions retain the exact body and idempotency key in memory. The minimal order page reads canonical authorized order details. Card collection occurs only inside Stripe Elements. Retry and cancellation target the original order; bounded status checks do not mark payments paid. The browser does not unlock carts, synthesize orders, or decide whether a webhook succeeded.

**Step 18:** Menu cards and sidebar edit actions share a single Material customization dialog. Public product details already contain effective modifier groups, defaults, variants and warnings, so opening the dialog needs one read, not one read per group. Signals track explicit IDs, quantity and plain-text notes. Integer-penny previews use the complete variant price in place of base price, add options once per unit, and multiply by quantity. Submitting validates against `products/{id}/validate-customization`; changed server prices require confirmation. Backend validation and basket pricing remain authoritative. There is no public limits endpoint: the UI uses the documented default ceilings (99 and 1000), and displays stricter server validation if configured. There is no price-lock token linking preview and persistence.

A root CartStore restores the current owner's `GET cart` after browser auth initialization. Explicit writes use existing HTTPS cookie/bearer and CSRF handling, no transfer caching, no client owner ID. A missing basket is resolved by `POST cart`; item creation and edit use `POST cart/items` and `PUT cart/items/{id}` with quoted If-Match. Editing retains the opening version. Failed writes trigger a read, not automatic mutation replay. Header, desktop line summary and mobile control share the returned totals. Nullable total/fee are not zero. Checkout, cart merge UI and scheduled time selection remain separate work.

**Step 17 ordering page:** `/menu` retains the customer shell, route metadata, public restaurant context and shared price formatter. The page-scoped signal `MenuStore` makes one anonymous `GET /api/v1/menus`; `menus[].categories[].subcategories` and `products` are the visible, ordered catalogue. Featured cards are selected from the current menu's summaries rather than requesting each product or fetching `/featured` again. Category navigation flattens the tree for rendering and synchronizes sections with one browser-only IntersectionObserver. Catalogue-wide search uses `products/search?q=&page=&pageSize=`, cancels stale requests, and appends returned `items` using `totalPages`. Details fetch `products/{id}` only when opened; variants are full prices, not supplements. Product allergen warnings come from that detail response, not the global allergen dictionary.

Restaurant branding, current availability and local weekly/special hours reuse `/restaurant`, `/restaurant/availability` and `/restaurant/opening-hours`. A single in-memory fulfilment intent uses the public availability flags. `POST /delivery/check-postcode` sends `{postcode}` and displays configured coverage, not an address verification or final basket quote. Read-only previews never add items. Managed `/api/media` URLs use the existing proxy; null or failed images retain their layout. The basket foundation reads `CartIndicator` only; no invented totals or cart mutation.

A **single Angular application** contains:

- Customer-facing website.
- Administrative portal.
- Shared UI components.
- Core services.
- HTTP interceptors.
- Authentication guards.
- Feature-specific models and services.

Conventions:

- Standalone components.
- Lazy-loaded feature routes (customer and admin areas loaded separately).
- Angular Signals for local and shared UI state.
- RxJS for asynchronous streams and HTTP.
- Reactive forms.
- Strict TypeScript and strict templates.
- SCSS styling.

Folder structure under `src/app`:

| Folder | Purpose |
|--------|---------|
| `core/services` | Application-wide singleton services (API clients, auth, configuration). |
| `core/models` | Shared models/contracts. |
| `core/guards` | Route guards (authentication, roles). |
| `core/interceptors` | HTTP interceptors (auth token, error handling). |
| `shared/components` | Reusable presentational components. |
| `shared/directives` | Reusable directives. |
| `shared/pipes` | Reusable pipes (e.g. currency formatting). |
| `layouts` | Customer and admin shell layouts. |
| `features/customer` | Customer website features. |
| `features/admin` | Admin portal features. |

The Client communicates with the backend **only through HTTP APIs** (and SignalR when introduced). During development, `/api` requests are proxied to the API via `proxy.conf.json`.

**Angular SSR** is a planned capability for the customer-facing website (SEO and first-load performance). It is not configured yet.

## 4. Dependency Rules (compile-time)

```
Domain            ← (no references)
Application       → Domain
Infrastructure    → Application, Domain
API               → Application, Infrastructure
UnitTests         → Domain, Application
IntegrationTests  → API
Angular Client    → (no backend project references; HTTP only)
```

- Dependencies point inward toward Domain.
- Circular dependencies are not permitted.
- Application defines interfaces; Infrastructure implements them; API wires them together through dependency injection.

## 5. Runtime Request Flow

```
Angular Client
   → API Controller
	  → Application Use Case
		 → Application Interface
			→ Infrastructure Implementation
			   → SQL Server
```

The runtime flow differs from the compile-time dependencies: the Application layer calls interfaces it owns, and the concrete Infrastructure implementations are injected at runtime by the API composition root.

## 6. Cross-Cutting Concerns

**Step 11 basket:** A cart is a separate aggregate, not a draft order. BasketService resolves ownership, takes the location write lock inside a serializable transaction, loads the aggregate and batches the distinct product IDs through the existing catalogue/customization services. This keeps the quote consistent with catalogue and promotion edits; the coarse lock trades per-location concurrency for simplicity. Application's CartPricingService accumulates item, pricing, promotion and checkout issues. Only identical product, variant, explicit options and instructions combine. Invalid items stay visible. A merge that exceeds limits rolls back both baskets rather than truncating quantities. Merge revokes the guest hash, keeps the customer's fulfillment choice/coupon on conflicts, and requotes the result.

Selling price is the variant **instead of** the base price, plus selected modifiers per unit, multiplied by line quantity. One normalized coupon takes precedence over automatic offers; an invalid attached coupon gives no discount and a warning until removed. Otherwise choose the largest explicitly automatic discount, then lowest offer GUID. Product offers use the aggregate qualifying product subtotal, including modifiers, once. `Offer.CalculateDiscount` caps at that amount and uses domain money rounding. Prices include VAT; do not add it again. The delivery minimum uses pre-discount food subtotal, not fees. Collection charge is zero; delivery charge and final payable total are unknown. Availability at the intended fulfillment time is independent of retaining basket contents. Revalidate at order creation and redeem codes transactionally **then**, never during cart operations.

Identity and SQL Server live in Infrastructure. Application defines auth DTOs, account and current-user interfaces, roles and policy names. The API owns bearer validation, scoped claims access, secure cookies, antiforgery and rate limiting. After routing/CORS, authentication resolves the principal, throttling uses that identity where available, and authorization defaults to authenticated access. Explicitly public health checks remain anonymous.

Each validated bearer request performs an indexed database check of session expiry/revocation, lockout and account state. This costs a database round trip; a JWT's signature alone is not evidence that its session remains active. Mutations serialize on the user row; admin role/status changes also serialize the active-admin decision. Password changes, role/status changes and logout revoke sessions; replay revokes the token family. No identity entity or HTTP context crosses into Domain.

- **Validation:** request validation in Application; all business-critical calculations (prices, totals, discounts, delivery charges, availability) performed on the backend.
- **Exception handling:** centralized middleware returning Problem Details responses.
- **Logging:** structured logging via the built-in `ILogger` abstraction.
- **Configuration:** business settings stored as data or configuration, never hardcoded. Secrets via user secrets / environment variables.
- **Time:** transactional timestamps stored in UTC; displayed in the restaurant time zone (Europe/London).
- **Money:** `decimal` for all monetary values.

### Restaurant calendar used by future ordering features

`RestaurantService` applies administrative workflows; `RestaurantAvailabilityService` evaluates now and requested fulfillment instants using `TimeProvider` and the stored restaurant time zone. `IRestaurantRepository` isolates SQL Server. The scoped repository resolves one restaurant (or the explicit `Restaurant:Id`); ambiguity is a conflict, not a first-row fallback. Schedule writers lock the selected restaurant and commit the complete change before auditing it.

Intervals are start-inclusive/end-exclusive and can cross midnight or the weekly boundary. On each local date a special override replaces **all** regular intervals and suppresses incoming carryover. Otherwise combine normal starts with the previous day's effective overnight tail, including special overnight intervals. Explicit special closure blocks the full date. UTC window boundaries use the OS time zone's DST rules: a missing wall-clock boundary advances to the first valid instant; an ambiguous start uses its earlier instant and an ambiguous end uses its later instant. Adjacent windows are merged for reporting the current closing time.

Physical opening is independent of order acceptance. Inactive locations, paused orders, or no enabled fulfillment method prevent ordering. A pause may supply a public closure message. Future fulfillment can be requested while physically closed if acceptance is on, the method is enabled and the requested instant is open, sufficiently far ahead for preparation and within the configured **local calendar day** horizon. GBP only; enabling scheduled ordering requires at least one future day. No order or payment is created.

## 7. Generic Product Customization Design (Modifier Engine)

### Managed images and catalogue time windows (Step 10)

Application defines stream-based processing, storage and management contracts. Infrastructure's SkiaSharp processor gates concurrent decodes, checks extension and actual codec, limits bytes and decoded pixels, rejects animation, applies encoded orientation and renders new transparent WebP pixels without copying private metadata. Product uploads generate a paired thumbnail. Existing HTTPS references are never fetched. Uploaded filenames supply only the extension, not a storage key.

Files are written with fresh immutable names before switching the SQL reference. The catalogue transaction locks the location during replacement. On failure, compensation checks database references before removing owned files. After commit a cleanup failure only logs a warning; leaked files are safer than deleting a referenced asset. Product rows, categories and both branding fields are checked, including inactive references. Reconcile orphans offline against a consistent database/volume backup (allow a grace period for in-flight uploads); no background cleaner. Restrict direct filesystem and SQL writes to trusted operators.

`ICatalogueAvailabilityService` reuses visible catalogue projections (manual availability, variants, effective required modifiers) and restaurant availability/fulfillment policy. Active windows are evaluated by restaurant-local weekday and wall time, start inclusive/end exclusive. Overnight tails carry into the next weekday including week wrap. During a repeated local hour both occurrences match the same schedule; skipped wall times never occur. No active windows means unrestricted. Menu and product restrictions intersect. Each response batch loads both sets, not per-product schedules. Current and future eligibility are calculated, never persisted. No next-opening estimate is returned for the intersection of all constraints.

Step 8 catalogue reads and writes are separate feature services (`IPublicCatalogue`, `ICatalogueService`), not generic repositories. Both use the configured restaurant resolver. Administrative writes acquire a SQL update lock on that location until commit, including hierarchy validation, changing default variants/primary images, reordering and replacing allergen links. This deliberately serializes catalogue edits for a single location. Product/variant full edits also compare the supplied SQL rowversion; menus/categories compare their last-update timestamp. No modifier or order snapshot is updated.

Public queries first resolve visible category IDs through active same-menu ancestors, then filter/project products in SQL. Nested menus group the projected rows by parent. Search and admin paging happen before materialization. Browsing does not depend on opening hours: use the Step 7 `/restaurant/availability` response separately to decide whether orders can be submitted now.

> Status: Step 9 implemented and built; live SQL/HTTP verification pending.

`ProductCustomizationValidator` in Application consumes the same visible product details as the public catalogue. SQL projections load effective assignments, their active options and declared warnings in batches, not once per selection. Catalogue summaries check required option capacity without loading the options. Restaurant acceptance and opening times remain separate from product orderability.

The scoped `IModifierManagement` implementation shares the catalogue's restaurant lock, transaction and structured audit logging. Full group and option edits compare the last-read UTC revision. Group rule changes check product overrides, including defaults; required active assignments must be removed or changed before their group is disabled. Assignments and options are retired without changing order snapshots. There are no nested groups, conditional dependencies or product-specific option prices.

Product customization is driven entirely by data. There is **no category-specific hardcoded logic** (no "if pizza then crust" code). Every customization is expressed as **modifier groups** containing **modifier options**, and groups are **reusable** — one group (e.g. "Choose sauce") can be assigned to many products.

### 7.1 Examples

| Product | Modifier groups |
|---------|-----------------|
| Burger | Choose meal option · Choose sauce · Choose additional toppings |
| Pizza | Choose size · Choose crust · Choose toppings |
| Milkshake | Choose size · Choose flavour · Choose extras |
| Waffle | Choose chocolate · Choose ice cream · Choose toppings |

Size can be modelled either as a product variant (when it changes the base price) or as a modifier group; the choice is made per product by data, not code.

### 7.2 Modifier Group

| Attribute | Description |
|-----------|-------------|
| Name | Customer-facing label, e.g. "Choose your sauce". |
| Description | Optional help text. |
| Required | Whether a selection is mandatory. |
| Minimum selections | Lower bound (≥ 1 when required). |
| Maximum selections | Upper bound. |
| Selection type | Single (radio) or multiple (checkbox/quantity). |
| Display order | Order within the product. |
| Default selections | Options pre-selected for the customer. |
| Active status | Inactive groups are hidden. |

### 7.3 Modifier Option

| Attribute | Description |
|-----------|-------------|
| Name | e.g. "Garlic mayo". |
| Additional price | `decimal`, may be zero. |
| Availability | Temporarily sold out / available. |
| Display order | Order within the group. |
| Active status | Inactive options are hidden. |

### 7.4 Assignment

Groups are assigned to products through a product–modifier-group link with a product-specific display order. The same group can be shared by many products, so editing a group updates all products that use it.

### 7.5 Backend Validation

Before an order is placed, the backend must validate every customization:

- Selected options belong to groups assigned to the product.
- Required groups are satisfied; min/max selection counts are respected.
- Groups, options, products, and variants are active and available.
- Prices are recalculated on the server from current data; client-supplied prices are ignored.

The validated names and prices are snapshotted onto the order (see [DATABASE.md](DATABASE.md)).

## 8. Architectural Restrictions

Do not introduce the following unless explicitly required in a future development step:

- Microservices.
- Kafka.
- RabbitMQ.
- Redis.
- Kubernetes.
- Event sourcing.
- Full CQRS infrastructure.
- MediatR.
- Generic repository abstractions.

Keep the application simple, maintainable, and extensible.
