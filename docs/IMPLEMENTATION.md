# Implementation Roadmap — Sweet Cream & Grill

## Roadmap

- [ ] **25C — final Render verification (local checks complete; live rehearsal pending).** [Runtime settings and staging checks](RENDER-LOCAL-SQLSERVER.md#render-settings-and-verification).

- [ ] **25B — Render to Windows SQL Express over Tailscale (prepared; deployment rehearsal pending).** See [operator runbook](RENDER-LOCAL-SQLSERVER.md).

- [ ] **25A — Render Docker preparation (container rehearsal pending).** Added a single-origin browser SPA/API image definition and [operator runbook](RENDER-DEPLOYMENT.md). Angular production build and Linux x64 Release publish succeeded. Local Release HTTP smoke checks covered SPA entry points, protected API denial, trusted-origin hub negotiation, liveness and unavailable-database readiness. Docker Linux engine was offline; no image, deployment, migration, production login or WebSocket session verified.

- [ ] **24O.9 — Responsive design and UI/UX verification.** Browser preflight blocked; no visual acceptance or presentation change. [Report](UI-UX-AUDIT-REPORT.md).

- [ ] **24O.6 — restaurant settings and delivery zones:** existing development services unavailable at preflight. [Ledger](E2E-PHASE-06.md); no application changes or verified milestone.

24O.5 expanded browser verification: QA catalogue creation/editing, independent public product card, list filters and six viewport sizes exercised. Step remains incomplete. [Ledger and outstanding cleanup](E2E-PHASE-05.md#expanded-execution--qa-e2e-1795997714363).

24O.5 portal retry: three populated screens captured, name validation observed, no persisted QA menu. No product fix or completed acceptance milestone.

24O.5 signed-in checkpoint: dashboard, Menus and Categories reached. Four later routes returned to login. Authentication is no longer wholly untested, but catalogue acceptance is still incomplete. [Observed results](E2E-PHASE-05.md#signed-in-navigation-evidence).

- [ ] **24O.5 — Admin catalogue E2E (blocked).** Verified the running development database, public menu and an existing managed WebP/thumbnail. Manual Admin sign-in unavailable. No protected workflow, write, visual fix or cleanup claimed. [Scenario ledger](E2E-PHASE-05.md).
  - Follow-up session: evidence from the earlier run was reviewed but not reproduced; the requested browser runner was unavailable. No implementation or acceptance milestone completed.
  - Latest retry used the existing MCP driver for both portal entry points. The frontend port refused connections; no product change or acceptance milestone.

- [ ] **24O.4 — Authentication and account management E2E (partial).** Registered Playwright exercised development customer flows and customer-role denial. Build results, browser evidence and outstanding operator/basket/revocation gates are recorded in the [per-case ledger](E2E-PHASE-04.md). No architectural or credential-policy change.

- [ ] **24O.3 — Cart and checkout browser verification (incomplete).** Executed registered Playwright against the running development system. Verified representative basket pricing, logical edit/remove/clear, persistence and postcode normalization. Reduced redundant guest CSRF calls and repeated the original menu workload; saved collection and scheduled catalogue corrections built but lack passing end-to-end retests. No QA orders created. [Execution history and remaining cases](E2E-PHASE-03.md).

- [ ] **24N — Customer order confirmation, tracking and history.** Implemented responsive status header, fulfillment overview, collection/delivery timeline, location/contact card, historical receipt, payment state and compact history cards. Existing authorized reads, SignalR/REST synchronization, payment recovery and pagination retained. Customer DTOs have no per-stage timestamp history, historical photos, separate cash balance, refund amount, delivery instructions or cancellation reason; these values are not inferred. Angular production build passed (7.830 s; 39.35 kB order-page lazy chunk). No automated tests, SQL state edits or financial transactions. Runtime status transitions, connection recovery, guest/customer access, five viewport sizes and before/after screenshots not verified. No pre-edit screenshot was available.

- [ ] **24M — Customer checkout.** Added a responsive form and receipt showing CartStore items before review and the server quotation afterward. Delivery-only fields use the saved basket postcode; configured payment choices use native radio indicators in forced-colors mode. A failed basket load offers a read-only retry. Checkout API, Stripe Elements, idempotency and recovery unchanged. Final Angular production build: 7.427 s, 374.38 kB initial. No automated tests or financial transactions. Browser viewport, checkout-flow and screenshot acceptance outstanding; no pre-edit screenshot captured.

  A subsequent manual debugger session returned “could not reproduce.” It did not record the checkout URL, viewport dimensions, or flows inspected. This is not a pass for the five viewport checks or for cash placement or Stripe test payment.

  In a separate preview check, the temporary breakpoint after `CheckoutService.PreviewAsync` evaluated the basket bound successfully but had zero hits. No evaluated quotation was observed in that session. To resume verification, use a populated development basket with saved fulfillment, open `/checkout`, and select **Review Order**; compare the estimate and returned quotation before any placement action.

  **Manual acceptance checklist (not yet verified):**
  - [ ] At 100% zoom, capture the populated checkout at 1920×1080, 1440×900, 1024px, 768px and 375px. Check the sticky receipt on desktop and normal-flow receipt on mobile, keyboard focus, and horizontal overflow. A matching pre-edit capture is not available in this session.
  - [ ] Guest collection: check the saved method and time, no address fields, invalid contact feedback, order notes, and the basket estimate before review.
  - [ ] Authenticated delivery: check contact prefill, postcode and address fields, address validation, and server-quoted delivery charges. Do not edit the permanent profile.
  - [ ] Review an eligible basket. Check that the returned quotation enables the correct final action, then edit a contact field and verify that placement requires a fresh review. Check that recoverable errors retain the draft.
  - [ ] On confirmed isolated development data only, verify cash placement and order navigation. Verify Stripe only if test mode is configured. Record unavailable methods as not exercised, never as passed. Redact personal and payment information from screenshots.

- [ ] **24L — Shared confirmation dialogs.** Implemented the shared decision styling and action labels for customer and administrative confirmations, including basket removal, catalogue and staff actions, discard prompts, order actions and refunds. Form-based commands retain their existing fields and save handlers. Angular production build passed in 9.391 s (374.38 kB initial). No automated tests or live operations run. Browser interaction approval was unavailable; desktop/mobile appearance, keyboard behavior, and before/after screenshots remain unverified.

- [ ] **24K — Full customer basket.** Responsive item rows, quantity and customization actions, promo panel, sticky summary, empty state and fulfillment/timing selection implemented. The Collection default was a draft, not a persisted method. Checkout now checks for an outstanding draft as well as the validated server quote. Existing CartStore, pricing and authentication contracts retained. Production build succeeded (7.823 s; basket-page lazy chunk 27.75 kB). No automated tests created or run. Manual viewport, basket flow and screenshot acceptance pending; no before/after measurements recorded.

- [ ] **24J — Menu search focus and shopping basket.** Implementation and production compilation verified; manual desktop/mobile acceptance pending.

The menu search now uses a wrapper-owned pink focus ring with a named clear icon; global focus and search debounce/cancellation are unchanged. Extracted the sticky desktop basket with actual count, managed thumbnails/fallbacks, server amounts, quantity/edit/remove actions, a compact empty state and disabled ineligible purchase actions. The mobile basket retains safe-area spacing and shows a labeled total or subtotal. Uses the same CartStore, mutation endpoints and customization dialog. No backend changes, migrations or automated tests. Final Angular production build: **10.535 s**, **373.42 kB** initial. No browser measurements, screenshots or live cart mutations recorded.

- [ ] **24I — Configurable customer footer.** Public footer and draft-only Website Footer tab implemented. The reactive editor previews content, visibility and ordered links in the same footer renderer, without browser storage or publishing. Discard resets to defaults. Final Angular production build **9.568 s**. No automated tests or browser verification. Save is explicitly disabled pending approval of persistent storage. Backend write validation, published reads and synchronization remain outstanding; no backend changes or migrations. See `ARCHITECTURE.md`.

- [ ] **24H — Customer menu header and layout.** Presentation implemented and production build verified; visual verification pending.

### Step 24H development record

Kept the original managed banner source, fallback, height, crop and radius. Compacted the name/status row, description, address and telephone; placed hours disclosure and basket scheduling together. Simplified the collection/delivery toolbar and placed API-driven menu tabs beside search on wide screens. Kept the postcode dialog, method selection, menu/search handlers, weekly and special hours, and mobile basket controls. No checkout, catalogue, backend or database changes.

Angular production build completed in **8.698 s** (373.42 kB initial). No automated tests. Browser inspection was not authorized; no screenshots, first-product coordinates or measured savings are available. At 100% zoom the five requested viewport checks and manual hours, fulfillment, postcode, scheduling and search checks remain open.

- [ ] **24G — Authentication presentation.** Implemented and production-built; manual acceptance pending.

### Step 24G development record

Redesigned `/auth/login`, `/auth/register` and `/admin/login` with a shared accessible field component, scoped auth styles, restaurant-managed branding and independently switchable password visibility. Replaced the generic customer wrapper with a responsive split layout; operator sign-in uses a separate centered card. Kept the registration DTO, service calls, session lifecycle, safe returns, guest basket merge and operator access check. No recovery UI was added: the API supports authenticated password change, not forgot/reset. No credentials were stored, no backend changes and no automated tests.

Angular production build succeeded in **7.885 s** (373.35 kB initial; 97.69 kB estimated transfer). No screenshots or manual viewport observations recorded. Live sign-in/registration, checkout return, basket merge, Admin/Staff access and 375/768/1440/1920px visual acceptance remain outstanding.

- [ ] **24F — Live Orders, History and Administrative Details.** Source implemented and production build verified; visual and operational verification outstanding.

### Step 24F development record

Updated the orders list and detail templates and added a scoped order workspace stylesheet, reusable live ticket, order formatting helpers and shared command dialog. The live queue keeps SignalR invalidation, reconnect refresh, optional sound and REST fallback. Live stage counts use the operations aggregate; completed uses the server's status-filtered `totalCount`. Grid only: the API paginates across stages. Expanded tickets load the authoritative detail/version and use permitted actions and `If-Match`. History retains filters in memory for the session; reporting is separately labeled and financial aggregates use the admin-only endpoint. Receipts, refunds and timeline display persisted values. No modifications to backend, payment or authorization rules.

Angular production build succeeded: **9.420 s**, **373.25 kB** initial, **97.76 kB** estimated transfer. No automated tests, fake orders, payments, refunds or deployment. No screenshots or authenticated browser results recorded. Requested viewport checks, SignalR/sound, role visibility and operational transitions on isolated development orders remain pending.

- [ ] **24E — Delivery Zones and Restaurant Settings.** Implemented and production-built; manual acceptance outstanding.

### Step 24E development record

Reworked `operations/zones` and `operations/settings` with separate templates, `management.scss`, a dedicated zone editor, reactive settings drafts and a settings-only navigation warning. Zone cards read actual postcode and charge subresources in bounded batches. Confirmed activation, revision checks, postcode matching, pricing and checker endpoints remain unchanged. Restaurant profile/address, versioned configuration and managed branding retain separate writes. Website and collection-instruction fields, matched zone name and provider health are not exposed by the respective contracts and are not inferred.

Angular production build succeeded in **6.860 s**, initial **373.73 kB** (97.84 kB estimated transfer). No automated tests or deployment. No before/after screenshots or authenticated visual results recorded. Desktop/tablet/mobile checks at 375, 768, 1024, 1440 and 1920px, plus persisted saves, status transitions, checker and image management, remain open.

- [ ] **24D — Opening hours and admin spacing.** Implemented and production-built; manual acceptance pending.

### Step 24D development record

Replaced weekly edit dialogs with a seven-day responsive inline editor, Material switches, multiple periods, copy-to-selected-days, overnight labels and a save/discard footer. The draft checks required/distinct times and cross-day/week overlaps before the existing snapshot check and whole-week PUT. Times display at minute resolution; untouched stored seconds are retained. Special dates retain their separate add/edit/delete requests and confirmations. Added scoped spacing tokens for admin cards, toolbars, controls, action groups and dialog footers. No changes to backend contracts, database or customer screens.

Angular production build: **6.252 s**, **373.67 kB** initial, **43.43 kB** opening-hours chunk. No automated tests run or created. Desktop/tablet/mobile inspection at 100% zoom, interaction with authenticated schedules, spacing review in the browser, and before/after screenshots remain outstanding. No restaurant data was modified for verification.

- [ ] **24C — Restaurant Overview dashboard.** Dashboard presentation implemented and production build verified; visual acceptance pending.

### Step 24C development record

Replaced the equal-weight status cards with period KPIs, an interactive daily gross sales chart, a fulfillment ring, a service pipeline and current availability. Added role-aware shortcuts, recent-order detail links and a compact financial breakdown. The dashboard uses its existing aggregate and bounded list requests; no chart package, comparison figures, seeded transactions, database changes or backend changes. Admin and Staff continue to use separate reporting endpoints. The production Angular build completed in **20.257 s** (369.92 kB initial; 26.26 kB lazy dashboard chunk). No automated tests were created or run.

Browser inspection was not approved in this session. No before/after screenshots or comparison to a supplied dashboard reference are available. At 100% zoom, 1440×900, 1920×1080, 768px and 375px layout, tooltip interaction, scrolling and authenticated navigation remain unverified. Do not treat compilation as design acceptance.

- [ ] **24B — Admin portal redesign.** Presentation changes built; authenticated visual acceptance pending.

### Step 24B development record

The Material theme and font imports were already present. The old admin templates emitted duplicate icons and relied on customer-sized headings, centered navigation links and minimally styled native controls. Added an admin-scoped stylesheet, shared page heading and status indicator, role-aware single-icon drawer, Material account menu, compact filter controls and contextual catalogue tables. Applied the presentation to the dashboard, orders, catalogue and product editor, restaurant operations, users, payments, account and login screens. Existing editor field definitions and API contracts remain in use.

Angular production compilation succeeded in 8.345 seconds (369.92 kB initial, 97.59 kB estimated transfer) after correcting a malformed opening-hours template. No automated tests or deployment. No before/after screenshots or reference comparison recorded. Verification at 375, 768, 1024, 1440 and 1920px, including protected pages, focus behavior and overflow, remains open. Compilation is not visual sign-off.

### Phase 1 — Foundation

- [x] 1. Solution setup and Clean Architecture.
- [x] 2. Copilot instructions and architecture documentation.
- [x] 3. Domain entities and business rules.
- [ ] 4. Entity Framework Core, database and migrations.
- [ ] 5. API infrastructure, logging and exception handling.

### Phase 2 — Backend

- [ ] 6. Authentication and role management.
- [ ] 7. Restaurant settings and opening hours — implemented and built; live API verification pending development credentials and provisioning.
- [ ] 8. Menu, categories and products APIs — implemented and built; live verification pending.
- [ ] 9. Generic product modifier engine — implemented and built; live verification pending.
- [ ] 10. Image management and menu availability — implemented and built; migration review and runtime verification pending.
- [ ] 11. Cart and pricing calculation engine — implemented and built; migration deployment and runtime verification pending.
- [ ] 12. Delivery zones and postcode validation — implemented and built; deployment and live verification pending.
- [ ] 13. Checkout and order placement — cash checkout implemented and built; deployment and runtime verification pending.
- [ ] 14. Stripe payment gateway — sandbox backend implemented and built; migration deployment and sandbox verification pending.
- [ ] 15. Order status and SignalR notifications — implemented and built; deployment and runtime verification pending.

### Phase 3 — Customer Website

- [ ] 16. Angular foundation, theme and routing — final Pink & White theme implemented and production-built; manual viewport review pending.
- [ ] 17. Reference-style menu and responsive layout — implemented and production-built; populated API and viewport sign-off pending.
- [ ] 18. Product customization and basket writes — implemented and production-built; manual persistence and responsive sign-off pending.
- [ ] 19. Shopping basket and checkout UI — client implemented and production-built; manual ordering and payment sign-off pending.
- [ ] 20. Order confirmation, tracking and history — client implemented and production-built; manual authorization, live update and layout sign-off pending.

### Phase 4 — Administration

- [ ] 21. Admin portal, authentication, dashboard and staff directory — implemented and build-verified; authorized browser and reporting sign-off pending.
- [ ] 22. Catalogue routes and product editor connected in 24A; authenticated CRUD and synchronization verification pending.
- [ ] 23. Live order management and restaurant settings — operational pages and balance read build-verified; authorized runtime sign-off outstanding.

### Phase 5 — Production

- [ ] 24. Security/performance review and read-only development checks performed; end-to-end acceptance blocked. Not ready for deployment.
- [ ] 25. Production build and deployment.

## Development History

### Step 25D — temporary demo image packaging (awaiting approved files)

Docker now checks WebPs recursively as the runtime user, prints relative paths, byte sizes and the validated count, and rejects an empty input. This checks packaging, not SQL reference coverage: the existing managed endpoint still expects flat filenames. Image inventory, Git tracking and image build have not been independently verified.

Added [approved WebP staging and verification instructions](../DeploymentImages/README.md). The root Docker build requires staged images and places them in the existing writable `/var/data/images` root. No approved binary assets were available through the workspace tools. Current DB comparison, file staging, Docker build, upload and post-deploy browser verification are pending; production roadmap status unchanged. New demo uploads on ephemeral storage may be lost on restart or redeploy.

### Step 25D — required Render SQL tunnel (runtime verification pending)

Removed the root image's unset/false direct-API branch. The entrypoint now requires the expected hostname and destination, confirms authenticated Running self status with bounded polling, and reports startup stages without raw daemon output. The API remains behind the upstream SOCKS CONNECT gate and strict SQL certificate checks. Added offline Docker build smoke checks for identity and bypass rejection. Source paths and startup order reviewed; the current image build and live readiness were not verified in this session. No unit tests, database changes, push or deployment. Step 25 remains open.

### Step 25C — strict SQL certificate pin and deployment review

Replaced tunnel-only CA bundle configuration with SqlClient 6.1.7 strict encryption and the exact Render-mounted public leaf `/etc/secrets/sqlserver.pem`. API and forwarder Release publish, Angular production build and Bash syntax passed. Isolated API startup probes accepted the strict connection string through the infrastructure gate, rejected non-strict and missing settings, and did not echo the synthetic password. No SQL login was attempted. Docker build blocked by the offline Linux engine; Render file permissions, tailnet reachability, certificate match and database readiness still require staging verification. No unit tests, migration, seed, push or deployment.

### Step 25B — private SQL tunnel preparation

Added opt-in non-root Docker tunnel supervision, a loopback TCP-to-SOCKS5 forwarder, tunnel-only SqlClient validation and an operator runbook. Angular production build, API compilation, Bash syntax and forwarder publish/launch verified locally. A loopback mock accepted four concurrent binary streams and half-closes; a refused upstream did not mark the forwarder ready. Linux Docker engine unavailable. Image startup, actual tailnet identity, certificate chain, SQL login and Render health remain unverified. No unit tests, migrations, data changes, push or deployment.

### Step 24A — catalogue routing and product editor correction

All six sidebar paths existed but were absent from the lazy component map. A generic fallback supplied the placeholder message and an independent sidebar condition supplied the Soon badges. The route map now requires a real component for each navigation key. No policy or API change. Added `catalogue/pages.ts` and `catalogue/staff-stock.ts`; updated admin routes, navigation, layout template/component and catalogue table styling. The previously orphaned collection/forms now manage menus, hierarchy, products, variants, images, modifiers/options, allergens, offers and coupons. Create the product first, then save related resources independently. Admin-only stock/price/structure editors remain protected; Staff use bounded public search plus the authorized product availability PATCH only.

Route and contract inventory (API paths relative to `/api/v1`; management resources under `admin/` unless stated):

| Admin route | Angular component | API integration and purpose |
|---|---|---|
| menus | CataloguePage / Collection | menus CRUD except delete, status, reorder, availability-schedules |
| categories | CataloguePage / Collection | categories list/create/update/status/reorder; category image POST/DELETE; menu and parent lookup |
| products; products/new; products/:id/edit | CataloguePage, ProductEditorPage, StaffStock | products list/detail/create/update/archive, status/availability/featured/reorder; nested images/upload, variants, modifier-groups, allergens, availability-schedules; Staff public products/search |
| modifiers | CataloguePage / Collection | modifier-groups, options, status/availability, reorder, modifier-options/{id}/allergens |
| allergens | CataloguePage / Collection | allergens reference GET/POST/PUT; product and option contains/may-contain assignments in their respective editors |
| promotions | CataloguePage / Collection | offers, offers/{id}/products, coupons, status and revision-checked updates |
| dashboard | Dashboard | dashboard/summary or operations, recent orders, public availability/payment methods |
| orders; orders/history; orders/:id | Orders, OrderDetail | orders/live, paged orders, details, allowed-action POSTs, operations, authorized hub; cash confirmation |
| payments | PaymentsPage | payments, detail/balance, refunds, refund reconciliation |
| restaurant-settings | SettingsPage | restaurant, settings, logo/banner; public payments/methods |
| opening-hours | HoursPage | restaurant/opening-hours and special-hours |
| delivery-zones | ZonesPage | delivery-zones, postcodes, charges; public delivery/check-postcode |
| users | Users | users directory, staff creation, roles/status |
| profile; password | ProfilePage, PasswordPage | signed-in session profile; auth/change-password |

Status for each row: **Implemented but Unverified** in the authenticated portal. Profile editing and staff password resets remain unsupported. Managed media uses the existing service and `%LOCALAPPDATA%\SweetCreamAndGrill\images` (directory checked in Step 24), not client assets. Angular production compilation passed, 6.094 s, 356.63 kB initial, catalogue pages lazy chunk 54.58 kB. No new backend build needed. No authenticated list, mutation, photo upload, public synchronization, direct URL/refresh or screenshot evidence yet. Build evidence does not close Q24-01 or Steps 22/23. No tests, migrations, reseeding or transactions.

### Step 24 — release assessment (not a deployment approval)

Reviewed dependency direction, public catalogue/checkout, operator routes, Identity and ownership, SignalR/outbox, payment evidence and refund limits, SQL query/index shapes, media processing and browser build configuration. Corrected scheduled live-queue selection, restaurant-zone checkout quote display, inconsistent private admin cache headers and eager Material snackbar loading. Release solution build: 10.76 s, 0 errors, 3 NU1510 warnings. Final production Angular: 11.923 s, 356.63 kB initial raw (baseline 501.95 kB). Dependency audit: npm runtime 0 advisories; NuGet advisory status unconfirmed. Profiles restored. Read-only SQL and HTTPS evidence is in the manual ledger. No transactional E2E, automated testing, load test, migration or deployment. Step 25 not started.

- [Defect register](QA-DEFECT-REPORT.md) and [manual verification ledger](MANUAL-VERIFICATION-REPORT.md)
- [Security](SECURITY-REVIEW.md), [performance and index recommendations](PERFORMANCE-REVIEW.md), [production gates and backup/recovery](PRODUCTION-READINESS.md)

### Step 23 — Live orders and restaurant operations

Activated the existing operator shell routes for live orders, paginated history, historical order detail, payments, restaurant settings, weekly/special hours and delivery zones. Live cards omit contact details; history uses server-side search, filtering, restaurant-local date boundaries and sorting. Operators accept or reject, set fulfillment minutes on acceptance/dispatch, prepare, mark ready/dispatch, confirm cash received and complete according to server-provided actions. Cancellation, configuration, merchant branding, pause/resume, finance and Stripe refund actions use their existing Admin-only policies. Refunds use a new read-only balance projection over the existing payment aggregate. No schema or payment processing changes. See API standards and architecture for route contracts and concurrency limitations.

**Build evidence:** Angular production passed strict TypeScript/templates and SCSS in 10.626 s, initial 501.95 kB (1.95 kB over the warning budget). An initial private-member collision was corrected. API Release build succeeded in 17.19 s, exit 0. Normal startup profiles restored. No database reset, reseed or migration, automated tests, live transactions or deployment. No demonstration orders, payments, refunds, changed settings or image uploads performed. No screenshots. End-to-end role denial, second-session concurrency, cash/Stripe sandbox, outbox-to-customer tracking, public settings/fees, managed image disk location and desktop/mobile verification remain open.

**Completion review:** Customer menu, customization, basket, promotions, fulfillment, scheduled ordering, guest/account checkout, cash/card, receipt, tracking and history have implementation evidence, not full runtime acceptance. Admin login, profile/password, dashboard and users were previously build-verified; catalogue management remains unfinished with placeholder routes. The Step 23 API lacks standalone estimate/delay, timed pause, separate cash flags per fulfillment method, zone identity in public postcode preview and atomic client-version checks on profile, hours and zone subresources. Use manual resume, existing transition estimates and server-side coverage results. Check sandbox credentials/webhook readiness and operator authorization privately before any runtime financial verification. Outstanding asset gaps include the official logo and incomplete catalogue imagery. No production readiness or Step 24 sign-off.

### Step 22A — Operator account and password management

The Pink & White account menu links to My Profile, Change Password, the customer website and sign out. Guarded `/admin/profile` displays the signed-in Admin or Staff member's names, email, roles and status. Profile details are read-only: the account API has no self-update operation. Staff password reset is not offered: there is no approved reset-token issuance, delivery and redemption workflow in the existing application.

`/admin/password` shows the configured Identity requirements (12 characters minimum, upper/lowercase ASCII letters, digit and non-alphanumeric character; API maximum 128), per-field visibility controls and confirmation. `POST /api/v1/auth/change-password` accepts current/new/confirm password, never a target user ID. It now checks origin/antiforgery and rejects unchanged passwords. The existing auth limiter, Identity current-password validation, transactional all-session revocation and JWT session check remain authoritative. Audit events identify the user and outcome, not the credentials. Success clears local auth, notifies other tabs and returns the operator to login. Existing development provisioning only creates a missing initial administrator and does not change an existing password.

Angular production build passed (9.035 s; 497.06 kB initial). The first build exposed a missing stylesheet reference and an unclosed template block in the unfinished catalogue component; only compilation issues were corrected. API Release build exited 0. Normal launch profiles restored. Manual authorized-account checks (invalid current/new password, mismatched confirmation, successful change, old/new login, second-session rejection and restart persistence) remain outstanding; no password was changed during implementation. No migrations, resets, reseeding, unit tests or automated integration tests.

### Step 21 — Administration foundation

Added `/admin/login`, guarded operator shell, responsive Material navigation, period dashboard, visual session notifications and Admin-only staff directory/actions. Reused the Step 6 session service, Step 15 reporting endpoints and existing SignalR manager. Extended only dashboard read models; no transactional or schema changes. Production Angular build: **6.540 s**, **496.70 kB** initial raw, including strict TypeScript/templates and SCSS. API Release build: **11.48 s**, **0 errors, 6 warnings**. The first Debug build encountered locked output DLLs. No dependency installation, automated testing, migration, account provisioning or financial transaction. Manual role matrix, SQL report/DST reconciliation, notifications, mobile/desktop and customer regression checks outstanding; no screenshots. No Step 22 work.

### Step 20 — Customer order confirmation and tracking

Upgraded the canonical confirmation/payment route with historical receipt, delivery/collection timeline, customer-safe status, estimated time, authorized live subscriptions, reconnection synchronization and bounded/backoff fallback. Added guarded account/history pages and date/status filters. No customer refund or reorder mutations. See architecture for contract limitations. Final Angular production build (strict TypeScript/templates and SCSS): **16.968 s**, **495.64 kB** initial raw; lazy order page **84.66 kB**, history **8.19 kB**. A timeline template parse error in the first build was corrected. Automated testing was excluded. No backend changes, migrations, order transitions or financial transactions. Browser, sandbox and viewport results pending; no screenshots. Step 21 not started.

### Step 19 — Basket and checkout UI

Added lazy basket, checkout, customer authentication and authorized order/payment pages. The existing CartStore supplies versioned edits, validation, coupons, explicit price acceptance and customer merge. Fulfillment supports postcode checks, cart pricing and restaurant-local scheduling. Checkout reviews an expiring backend quotation; cash and card share idempotent placement. The card flow uses Stripe Payment Element and the existing order's payment endpoints. See the architecture and README for boundaries and recovery limitations.

Final production Angular build: **8.907 s**, **494.81 kB** initial raw, including strict template/TypeScript and SCSS compilation. Browser workflows and the 375/430/768/1024/1440 px layouts are not yet signed off. No manual order or payment placed. Automated testing explicitly excluded. No backend, migrations, opening hours or seed changes. Step 20 not started.

### Step 18 — Product customization and add/edit basket

Replaced the read-only preview with dynamic variant and modifier controls, quantity, instructions, allergen summaries, local price estimates, backend validation and versioned cart integration. Existing availability remains authoritative; no scheduling workaround. Header, desktop sidebar and mobile control consume the shared basket. Production strict Angular compilation: 9.899 s, 485.23 kB initial raw, 54.22 kB lazy menu chunk. Browser persistence, owner transitions and viewport sign-off pending. No automated tests or backend, schema, payment or seed changes. Step 19 not started.
### Step 17B — Supplied development image import

Verified the seed-owned restaurant and 30 live products in Development LocalDB. The explicit `--development-images` operation reused managed uploads to replace 13 primary seed placeholders, verified 13 main/thumbnail pairs in storage, and set the previously empty banner. The API startup project compiled and the apply operation exited 0. Fourteen assets missing, three held for review; see [source manifest](DEVELOPMENT-IMAGE-SOURCES.md). Browser rendering not independently verified. No tests, migrations, theme changes or Step 18 work.

### Step 17A — Menu presentation refinement

Refined customer header, banner fallback, fulfilment controls, search, responsive navigation, cards and basket. Product-specific problems remain distinct from restaurant-wide closure. The API exposes current delivery/collection availability and a separate scheduling flag, not method-specific future eligibility; no future slot selection or purchase action was introduced. The seed image generator draws a plate illustration, not food photography. Approved replacement media and runtime visual sign-off remain outstanding. Angular production build: 8.656 s, 484.14 kB initial raw, 37.00 kB lazy menu chunk, no warnings reported. No automated tests or backend/data changes.

### Step 17 — Customer ordering menu

Replaced the placeholder with restaurant branding, local weekly and special hours, delivery/collection intent and postcode coverage, nested category navigation, featured and standard product cards, cancellable paginated public search, prices, server availability, allergen warnings, and read-only previews. Desktop uses sticky category and basket columns at 1280px; smaller layouts use scrolling categories and a conditional mobile basket control. No cart writes, customization, checkout or Step 18. Angular production build succeeded (6.077 s; 484.28 kB initial raw). Automated testing was explicitly excluded. Step 16A writes remain unconfirmed; its expected counts are not observed records. Real food photography, any approved banner/logo and populated catalogue/browser verification remain outstanding.

### Step 16A — Optional development catalogue (implementation; write verification pending)

Added an explicit Development-only SQL Server seed command and [runbook](DEVELOPMENT-SEED-DATA.md). Read-only preflight connected and reported no pending migrations. Target isolation, complete solution build, committed insertion counts, repeat-run behaviour and post-seed API reads still require verification. No migrations, automated tests, live transactions or Step 17 work. The original 25-step roadmap is unchanged.

### Step 16 correction — Final Theme 5: Pink & White

Shared customer, admin and Material styles now follow [DESIGN-SYSTEM.md](DESIGN-SYSTEM.md): #C42D79 primary, #FFFFFF header and page, #FCE4EF soft accent and footer, #252525 text. Burgundy and Cream are no longer approved brand colours. This supersedes older prompts; future theme changes require explicit project owner approval. Updated the development-only preview without changing routing, restaurant data or backend behaviour.

Angular production compilation completed in 7.589 seconds after correcting a preview stylesheet syntax error (478.64 kB initial raw bundle). No automated tests executed. Responsive behaviour and real imagery still need visual sign-off at 375, 768 and 1440px. Step 17 not started.

### Step 1 — Solution Setup and Clean Architecture (completed, verified)

**Delivered**

- Projects: Domain, Application, Infrastructure, API (.NET 10), Client (Angular 22 via `.esproj`), UnitTests and IntegrationTests (xUnit), all in `sweetcreamandgrill.slnx`.
- Clean Architecture project references; initial folder structure; minimal `Program.cs` (controllers, HTTPS redirection, Development OpenAPI).
- Angular: standalone components, strict TypeScript/templates, routing, SCSS, zoneless, `/api` proxy to `https://localhost:7170`, placeholder page.
- Root `.gitignore` and `README.md`.

**Decisions**

- Angular 22.3.0 with TypeScript 6 and Vitest (CLI defaults); SSR disabled for now.
- Angular integrated through `Microsoft.VisualStudio.JavaScript.Sdk` `.esproj`.
- Template `UseAuthorization` removed until authentication is introduced.

**Verification**

- `dotnet build`: succeeded, 0 warnings, 0 errors.
- Angular production build: succeeded.
- Angular unit tests: 2 passed. .NET test projects: no tests yet (by design).
- API started (`/openapi/v1.json` → 200); Angular dev server served the app; `/api` proxy reached the API.

**Known issues**

- No Git repository initialized yet.
- PowerShell execution policy blocks `npm.ps1`; use `npm.cmd` or adjust policy.
- `dotnet build` of the solution does not build the `.esproj`; build it directly or use Visual Studio.

### Step 2 — Copilot Instructions and Architecture Documentation (completed)

**Delivered**

- `.github/copilot-instructions.md`, `docs/REQUIREMENTS.md`, `docs/ARCHITECTURE.md` (including the generic modifier engine design), `docs/DATABASE.md`, `docs/API-STANDARDS.md`, `docs/CODING-STANDARDS.md`, this file; README updated.

**Decisions**

- Modular monolith with Clean Architecture; URL-path API versioning (`/api/v1/`); RFC 9457 Problem Details; data-driven reusable modifier groups; order snapshots for historical integrity.
- This file is the single source of implementation progress.

**Verification**

- All 7 documentation files present; 0 broken relative Markdown links.
- Dependency rules in ARCHITECTURE.md match the existing `.csproj` project references.
- No source code, project references, or framework versions modified.
- Solution build: succeeded, 0 warnings, 0 errors. Built to a temporary artifacts path because a running `SweetCreamAndGrill.API` process (likely a Visual Studio debug session) locked the default `bin` output.

**Known issues / outstanding decisions**

See [Outstanding Decisions](#outstanding-decisions).

### Step 3 — Domain Entities and Business Rules (completed, verified)

- Implemented the domain model, enums, `Money`/`Address` value objects, `DomainException` and business rules in `SweetCreamAndGrill.Domain` (see [DATABASE.md §7](DATABASE.md#7-implemented-domain-model-step-3)).
- Added 93 domain unit tests in `tests/SweetCreamAndGrill.UnitTests/Domain`.
- Domain has no project or package references.
- Solution build: succeeded, 0 warnings, 0 errors (temporary artifacts path). Unit tests: 93 total, 93 passed, 0 failed.
- Fixed malformed first line of `docs/REQUIREMENTS.md`.

## Outstanding Decisions

### Step 15 — Order status and SignalR notifications

Added `OrderManagement`, dashboard queries, operator REST actions, order-tracking tickets and `OrderHub`, notification contracts, SQL outbox and bounded dispatcher. Extended the existing order, cash payment, checkout, Stripe reconciliation and customer status paths. No new packages, frontend code or Step 16 work. Full solution builds succeeded before scaffolding and after inclusion of the generated migration. EF used `ApplicationDbContextFactory` on the single scaffold attempt. Reviewed `Up`/`Down` of `20261127204432_AddOrderManagementAndNotifications`: one outbox table, two indexes, three audit/version columns. **Not applied.** No manual HTTP, live OpenAPI, SignalR or database verification performed. No orders, charges or refunds created. Unit tests: Not executed — excluded from this step. Automated integration tests: Not executed — excluded from this step. Live financial transactions: Not performed.

**Backend readiness review (source/build only):** controller inventory and composition include Identity/JWT, restaurant settings/calendar, catalogue/modifiers/images/schedules, promotions, carts, delivery, checkout, customer orders, Stripe sandbox payments/refunds, operator lifecycle, reports and SignalR. Public discovery routes allow anonymous access; cart and checkout use guest/customer ownership plus HTTPS/antiforgery. Private order tracking requires ownership or a guest order grant. Admin/Staff operations, Admin-only money/reports and scoped hub grants remain separate. See API-STANDARDS.md for route groups and frontend sequencing.

Review migrations in order: InitialCreate, the empty Identity migration, mixed Identity/image/scheduling migration, cart, delivery, checkout, payments, then order management. Back up, inspect scripts and confirm the isolated target before any deployment. Manual command from solution root (not executed): `dotnet ef database update 20261127204432_AddOrderManagementAndNotifications --project src/SweetCreamAndGrill.Infrastructure --startup-project src/SweetCreamAndGrill.API --context ApplicationDbContext`. Configure a development connection, JWT signing key, persistent Data Protection keys, trusted HTTPS origins, identity provisioning and an active restaurant with settings, hours, catalogue and actual delivery coverage. Cash does not need Stripe. Optional sandbox card verification requires the Step 14 sandbox keys, matching signing secret and configured webhook. Historical JWT/provisioning blockers were not reinvestigated.

Before release: exercise the SQL upgrade, competing operators, refund interruption/recovery, cash reconciliation, authorization and role revocation, guest isolation, SignalR reconnect/duplicate handling, outbox leases/retry exhaustion, time-zone reporting and proxy configuration in isolation. Configure privileged MFA/account recovery, secret rotation, audit/retention, monitoring, financial exception handling and payment compliance review. Customer cancellation and automatic coupon restoration remain unapproved. No production-readiness claim.

### Step 14 — Stripe payment gateway

Implemented sandbox-only Payment Intents, owner-authorized session and retry, signed webhook reconciliation, immutable awaiting-payment snapshots, cart locking, coupon capacity reservation, administrator reconciliation and audited full/partial refund requests. Cash remains independent of Stripe configuration. New files are in Application `Features/Payments`, Infrastructure `Payments` and API `Controllers/PaymentsController` and `Controllers/Admin/PaymentsAdminController`. Updated checkout, domain transitions, persistence mappings, DI, authorization and operator/API documentation. No frontend or Step 15 work.

Official Stripe.net 48.0.0 restored for net10.0; inspected the installed assembly's pinned API version (`2025-03-31.basil`). Restore reported three NU1510 warnings on existing configuration dependencies. Initial compile found unrestored Stripe references and an ambiguous LINQ keyword; after restore and correction the complete solution built before migration generation and again including generated code. EF used `ApplicationDbContextFactory` on the single scaffold attempt. Reviewed the migration operations; no migration was applied. After review of preceding migrations and confirmation of an isolated target only: `dotnet ef database update 20261127203422_AddPaymentGatewayIntegration --project src/SweetCreamAndGrill.Infrastructure --startup-project src/SweetCreamAndGrill.API --context ApplicationDbContext`.

No sandbox credentials/database pair was confirmed. API/OpenAPI startup, actual 3DS and decline flows, simultaneous webhook/refund requests, cancellation races, provider recovery and SQL upgrade/downgrade were not runtime-verified. Before release, exercise these in isolation; assign operators to expired sessions, captured-but-unfulfillable orders, unmatched Dashboard refunds and operations beyond the idempotency window. Reconcile such discrepancies against Stripe records; never retry with a new key just to clear an exception. Production needs a separate reviewed live-mode configuration, credential rotation and key management, monitoring/alerting, external refund and reversal resolution procedures, and a PCI/security review. No PCI compliance claim.

Unit tests: Not executed — excluded from this step. Automated integration tests: Not executed — excluded from this step. Live financial transactions: Not performed.

### Step 13 — Checkout and order placement

Added shared guest/customer checkout evaluation, short-lived protected quotes, serializable cash submission, order and modifier snapshots, scoped idempotency, transactional coupon usage, cart conversion, guest confirmation cookies and owned order history/status endpoints. Placement does not accept a payable amount or customer ID. No payment gateway or order lifecycle management was added.

Verification: the initial build exposed a missing Data Protection framework reference and a catch-variable naming conflict. Both were corrected. The full solution built before migration generation and again with the generated migration included. EF used `ApplicationDbContextFactory` on the single scaffolding attempt. Reviewed `Up` and `Down` for `20261127202650_AddCheckoutAndOrderPlacement`: receipt table with restrictive FKs, cart uniqueness, filtered guest-hash uniqueness and order-number sequence only. **Not applied.** No old migrations were edited. After reviewing the previously pending migrations and confirming the target database, the deployment command is `dotnet ef database update 20261127202650_AddCheckoutAndOrderPlacement --project src/SweetCreamAndGrill.Infrastructure --startup-project src/SweetCreamAndGrill.API --context ApplicationDbContext`.

DI, controller routes, ownership predicates, quote comparison, transaction, snapshots, coupon and replay paths were reviewed in source. No isolated, provisioned checkout environment was confirmed; no live API/OpenAPI checks, orders, coupon redemptions or database updates were performed. Before release, verify successful placement and rollback, concurrent duplicate requests and coupon exhaustion, lost-response replay, saved-address isolation and guest access/expiry in an isolated migrated database. Configure durable protected keys, audit existing order numbers, and decide tax allocation, retention and cancellation/redemption policies. Step 14 not started.

Unit tests: Not executed — excluded from this step.

Automated integration tests: Not executed — excluded from this step.

### Step 12 — Delivery zones and postcode validation

Implemented UK postcode normalization, restaurant-scoped zone administration, coverage resolution, charge configuration, eligibility and pre-discount threshold calculations. Delivery quotes and fulfillment reuse the existing cart identity, CSRF, revision and price-acknowledgement flows. No data was seeded and no order or payment functionality was added.

The full solution built before migration generation and again with the generated migration included. EF used `ApplicationDbContextFactory` and generated `20261127201701_AddDeliveryZoneConfiguration` in one attempt. Reviewed `Up`/`Down`: two nullable cart columns and one filtered unique charge index. **Not applied.** Review the pending mixed Identity/scheduling migration, cart migration and legacy delivery data before deploying. For a reviewed target only: `dotnet ef database update 20261127201701_AddDeliveryZoneConfiguration --project src/SweetCreamAndGrill.Infrastructure --startup-project src/SweetCreamAndGrill.API --context ApplicationDbContext`.

Routes, authorization policy references, registrations and calculation paths were inspected in source. Manual API and live OpenAPI verification were not performed; HTTP behavior, cookie migration and concurrent SQL updates remain runtime-unverified. The previously recorded development JWT/provisioning blockers were not investigated. Unit tests: Not executed — excluded from this step. Automated integration tests: Not executed — excluded from this step.

### Step 11 — Cart and pricing


Implemented separate guest/customer baskets, expiration, versioned mutations, explicit merging and price acknowledgement; batched catalogue quotes, scoped promotions, minimum checks and delivery-pending totals. Code review of the supplied collection example: (£5.99 + £0.50 + £2.50) × 2 + £4.99 = £22.97; 10% rounds to £2.30; collection total £20.67. This was not an executed API check.

`20261127200554_AddCartAndPricing` scaffolded once, after Step 10. Includes the four cart tables and two opt-in offer flags. Not applied. Review the preceding mixed Identity/schedule migration before deployment. Full solution build succeeded including generated migration code. One startup attempt stopped before HTTP listening: `System.InvalidOperationException: Configure Jwt:SigningKey.` Live OpenAPI, ownership, merge races and SQL pricing remain unverified. No order placement, coupon redemption, payment, or Step 12 work. Unit tests and automated integration tests: not executed — excluded from this step.

### Step 10 — Image management and menu availability

- Implemented local immutable WebP storage, SkiaSharp processing, admin image routes, recurring menu/product schedules and batched catalogue availability. No Angular changes or data seeding. Infrastructure references SkiaSharp and SkiaSharp.NativeAssets.Linux.NoDependencies 3.119.1; the published SkiaSharp manifest declares MIT.
- Full solution build succeeded after scaffolding. The single `--no-build --verbose` EF command used `ApplicationDbContextFactory` and generated `20261127195756_AddImageManagementAndAvailabilitySchedules` and its snapshot. **Not applied.** The generated diff includes pending Step 6 Identity tables as well as both schedule tables. Review the combined migration, rollback impact and target database before any deployment. Neither earlier migration was edited.
- One development startup attempt stopped before listening: `System.InvalidOperationException: Configure Jwt:SigningKey.` Uploads, native decoding, file cleanup, SQL schedule evaluation, HTTP and OpenAPI remain runtime-unverified. No database update or manual upload. Unit tests and automated integration tests: not executed — excluded from this step. No Step 11 work.

### Step 9 — Generic product modifier engine

- Added group/option management, reusable product assignments and overrides, effective defaults and availability, option allergens, and read-only server-priced product customization validation. Extended existing catalogue reads and writes; no domain/schema changes, migrations, seeds, orders or cart records.
- Full solution build succeeded. Reviewed route policies, scoped registrations, bounds/default compatibility, option capacity and per-unit price calculation. One development startup attempt failed before listening (`System.InvalidOperationException: Configure Jwt:SigningKey.`). Live OpenAPI, HTTP responses, translated SQL and concurrency behavior were not verified. The outstanding Step 6 Identity migration was not changed.
- Unit tests: Not executed — excluded from this step. Automated integration tests: Not executed — excluded from this step. No Step 10 work.

### Step 8 — Catalogue APIs (implemented; runtime verification pending)

Public catalogue queries and protected menu/category/product/variant/image/allergen management use existing entities and tables. No dependencies, mappings, migrations, seeds or frontend changes. Full solution build succeeded. Reviewed scoped DI registrations, route policies, ancestor visibility and replacement-price rules in source. One development API startup failed before listening: `System.InvalidOperationException: Configure Jwt:SigningKey.` No live OpenAPI, HTTP, EF query or concurrency verification claimed. Step 6 Identity schema remains unresolved; Step 7 previously found no provisioned restaurant. No retries or database writes. Unit tests and automated integration tests were not created, modified or executed for this step.

### Step 7 — Restaurant settings and opening hours

- Added public restaurant information, hours and availability; administrative profile, settings, order acceptance, weekly replacement, special-hours CRUD and explicit provisioning. Reused the existing ManageRestaurant policy, four restaurant tables and settings rowversion. No migrations, frontend changes or sample business data.
- Full solution build succeeded. Reviewed route declarations, DI, authorization and calendar logic. Read-only counts in the local development database: Restaurants **0**, RestaurantSettings **0**. No database writes performed during verification.
- One development startup attempt failed before HTTP listening: `System.InvalidOperationException: Configure Jwt:SigningKey.` No live endpoint or OpenAPI verification. The Step 6 Identity migration remains unresolved; protected endpoints also require functional Identity provisioning. The prior RestaurantSettings uniqueness test was not investigated.
- Unit tests: Not executed — excluded from this step. Automated integration tests: Not executed — excluded from this step. No Step 8 work.

### Step 6 — Authentication and role management (partial; not release-ready)

- Identity, token services, versioned auth/admin APIs, authorization and explicit target-confirmed provisioning implemented. Infrastructure and API project builds succeeded during implementation; the final solution build also succeeded. No application startup or endpoint verification claimed.
- `20261127152725_AddIdentityAndAuthentication` exists but its Up and Down are empty. **Do not use it as evidence that the schema exists.** One corrective scaffold (`CreateIdentityAuthenticationSchema`, `--no-build --verbose`) produced no output and was stopped, exit 1. No corrective migration file was found. No migrations deleted, no database update or bootstrap executed. Inspect a corrected model diff, especially nullable historical Customer links, before applying anything.
- Added an isolated HTTP/SQL registration, role, CSRF and concurrent replay scenario. Authentication integration tests: not executed during recovery. SQL concurrency, authorization, bootstrap, HTTP behavior and migration upgrade remain unverified.
- Unit Tests: Not executed — excluded from the current implementation scope. Step 4 RestaurantSettings uniqueness verification remains unresolved and untouched.
- Release blockers: verified email and MFA for privileged accounts; password recovery and staff invitation/activation workflow; complete targeted security verification. Step 7 has not started.

| Area | Decision needed |
|------|-----------------|
| Payments | Confirm Stripe as payment provider; payment methods (cards, Apple Pay, Google Pay); refund policy. |
| Tax | Whether menu prices include VAT; VAT display on receipts. |
| Delivery | Postcode-based vs. distance-based zones; postcode granularity; delivery charge rules. |
| Ordering | Scheduled ordering window and slot length; order lead times; cancellation policy. |
| Customers | Data retention period (UK GDPR); marketing consent. |
| Roles | Final admin role set (e.g. Administrator, Manager, Staff). |
| Notifications | Customer email/SMS confirmation provider. |
| Hosting | Target hosting platform and SQL Server edition. |
| Image storage | Local file storage vs. cloud blob storage. |
