# API Standards — Sweet Cream & Grill

> Status: **Planned standards.** Endpoint examples in this document are illustrative only; no controllers or endpoints exist yet.

## 1. RESTful Design

### Step 15 operator and tracking contract

- `GET /api/v1/admin/orders` and `/live`: page/pageSize (max 100), number, status, type, method, payment, from/to, requestedFrom/requestedTo, customer name and scheduled true/false. Upper date bounds are exclusive. Sort list by CreatedAtUtc, RequestedFulfillmentAtUtc, EstimatedFulfillmentAtUtc, OrderNumber or TotalAmount, with descending flag. Live includes all future scheduled actionable orders, prioritizes Pending then fulfillment deadline, with ID tie-break. `requested == null` means ASAP. General list supports separate AwaitingPayment inspection.
- `GET /api/v1/admin/orders/{id}` returns snapshots, contact, payment/refunds, internal history, allowed actions and version/ETag. `GET .../{id}/history` is operator-only. POST suffixes: `accept`, `reject`, `start-preparation`, `ready-for-collection`, `out-for-delivery`, `complete`, `cancel`, `confirm-cash-payment`. Supply the current `If-Match` and ordinary CSRF header. On 409 refresh before offering the action again. For accept send `{ preparationMinutes }` or `{ estimate }` and optional `message` (customer-visible; never include private notes). Delivery dispatch accepts `estimate`; complete accepts `cashReceived: true` for explicit combined cash confirmation. Use `{}` when an action body is expected but no option is needed. Reject/cancel require `reason`. ManageOrders grants Admin/Staff operations, discretionary cancel requires Admin, arbitrary refunds/reconciliation require ManagePayments.
- `GET /api/v1/admin/dashboard/operations` (ManageOrders): actionable workload across dates; financial fields null. `/admin/dashboard/summary` (ViewReports): orders created today that reached Pending, grouped by current state/type, plus future actionable scheduled count. Financial values are in configured restaurant currency, by capture/refund processing date, not order date; net = captured minus confirmed refunds. Restaurant-local midnight boundaries are converted separately to UTC. Not accounting statements.
- Customer `GET /api/v1/orders/{id}/status` returns the status snapshot, estimate and monotonic `orderVersion`. For guests POST `.../{id}/tracking-ticket` with the existing order cookie and CSRF header to obtain a short-lived protected ticket; never log it or place it in a URL. Guest access cookies retain their narrow paths.
- Hub `/hubs/orders`: JWT in **Authorization header only**. Browser JWT clients should explicitly select SignalR LongPolling (WebSocket/SSE access-token query strings are rejected). Guest browser WebSockets can pass their ticket as a hub method argument. Origins must be configured explicitly. Invoke `SubscribeToRestaurantOrders()` or `SubscribeToOrder(orderId, ticketOrNull)`, `UnsubscribeFromOrder(orderId)`. No arbitrary group names or hub writes. Operator grants recheck session, profile and role membership. Guest grants recheck the underlying per-order permission. Connections are capped at one minute and authenticated connections also close on auth expiry. Refresh credentials/tickets and rejoin after disconnect; revocation is bounded, not instantaneous.
- Consume `NewOrderReceived`, `OrderStatusChanged`, `OrderRejected`, `OrderCancelled`, `OrderPaymentStatusChanged`. Payload: eventId, eventType, orderId, orderNumber, orderStatus, orderVersion, occurredAtUtc and optional customer-facing message. No address, private reason, contact, payment secret or amount. Load REST initially, subscribe, then refresh REST to close the subscribe race. Ignore duplicate IDs/older versions; refresh on version gaps, payment notices, reconnect and explicit hub closure. Reconnect with bounded backoff, including server-initiated closure. Fetch operator history only through authorized REST.

- Resources are nouns, plural, lowercase, kebab-case where multi-word (e.g. `/api/v1/delivery-zones`).
- Controllers are resource-based and named after the resource (e.g. `ProductsController`, `OrdersController`).
- Controllers are lightweight: they delegate to Application use cases and map results to HTTP responses.

## 2. Routing and Versioning

- Base route: **`/api/v1/`**.
- Public customer endpoints: `/api/v1/{resource}`.
- Protected administrative endpoints: `/api/v1/admin/{resource}`.
- Versioning strategy: URL path segment (`v1`). A new major version (`v2`) is introduced only for breaking changes; non-breaking additions stay in the current version. No versioning package is introduced until a second version is actually needed.

## 3. HTTP Methods

| Method | Use |
|--------|-----|
| GET | Read a resource or collection. Safe and idempotent. |
| POST | Create a resource or invoke an action (e.g. cart validation). |
| PUT | Replace a resource. Idempotent. |
| PATCH | Partial update (e.g. order status). |
| DELETE | Remove or deactivate a resource. Idempotent. |

## 4. HTTP Status Codes

| Code | Use |
|------|-----|
| 200 OK | Successful read/update with body. |
| 201 Created | Resource created; include `Location` header. |
| 204 No Content | Successful update/delete without body. |
| 400 Bad Request | Malformed request or validation failure. |
| 401 Unauthorized | Missing/invalid authentication. |
| 403 Forbidden | Authenticated but not permitted. |
| 404 Not Found | Resource does not exist (or is not accessible to the caller). |
| 409 Conflict | Concurrency conflict, duplicate, or invalid state transition. |
| 422 Unprocessable Content | Business rule violation (e.g. below minimum order, outside delivery zone, restaurant closed). |
| 429 Too Many Requests | Rate limited. |
| 500 Internal Server Error | Unhandled error (no internal details exposed). |

## 5. Request and Response DTOs

- Never expose EF Core entities; always use explicit request/response DTOs.
- Naming: `{Action}{Resource}Request` (e.g. `CreateProductRequest`), `{Resource}Response` / `{Resource}Dto` (e.g. `ProductResponse`).
- JSON property names use camelCase.
- Monetary values are `decimal` in C# and serialized as JSON numbers with currency provided separately (e.g. `"currency": "GBP"`).
- Clients never send authoritative prices or totals; the server calculates them.

## 6. Errors and Validation

- All errors use **RFC 9457 Problem Details** (`application/problem+json`).
- Validation failures return `400` with a `ValidationProblemDetails` body containing an `errors` dictionary keyed by field name.
- Business rule violations return `422` with a stable machine-readable `type`/`code` extension.
- Include a `traceId` extension for correlation; never include stack traces or sensitive data.

## 7. Pagination, Filtering and Sorting

- Large collections are paginated: `?page=1&pageSize=20` (maximum page size enforced server-side).
- Paged responses include `items`, `page`, `pageSize`, `totalCount`.
- Filtering through query parameters named after fields (e.g. `?status=Pending&categoryId=…`).
- Sorting: `?sort=name` / `?sort=-createdAt` (prefix `-` for descending).

## 8. Asynchronous Operations and Cancellation

- All database and external service operations are asynchronous.
- Every controller action and Application method performing I/O accepts and passes through a `CancellationToken`.

## 9. Date and Time

- Timestamps are serialized as ISO 8601 in UTC (e.g. `2026-01-15T18:30:00Z`) using `DateTimeOffset`/UTC `DateTime`.
- Restaurant-local values (opening hours, scheduled slots) are documented as local to the configured restaurant time zone and include the time zone identifier where relevant.

## 10. Security

`/api/v1/auth`: POST `register` (202 for both success and duplicate), `login`, `refresh`, `logout`, `change-password`; GET `me`, `csrf`. `me` and password change require bearer authentication. Registration never accepts role assignment. Store access tokens only in browser memory. Never put tokens in URLs or persistent browser storage. Refresh/logout use the refresh cookie plus a request token from `csrf` in `X-CSRF-TOKEN`; obtain it using the same authentication state as the subsequent call (normally no Authorization header). Browser Origin must be explicitly trusted; prefer same-origin HTTPS and the frontend proxy. The refresh cookie is Secure, HttpOnly, SameSite=Strict and scoped to `/api/v1/auth`.

`/api/v1/admin/users`: GET collection (`page`, `size`, optional `search`) or `/{id}`, POST `/staff`, PATCH `/{id}/status`, PUT `/{id}/roles`. `ManageUsers`, `ManageMenu`, `ManageOffers`, `ManageRestaurant`, `ViewReports`: Admin only. `ManageOrders`, `ManageProductAvailability`: Admin or Staff. Customer operations must enforce ownership independently of role. Public guest checkout is deferred. Staff creation is a controlled admin operation, not a public invitation service.

- **Authorization:** role-based endpoint authorization; all `/api/v1/admin/*` endpoints require an administrative role. Public endpoints are explicitly marked anonymous.
- **Order ownership:** customer order endpoints must enforce ownership (registered customers can only access their own orders) or secure guest access via an unguessable order access token — never by sequential order ID alone.
- **Idempotency:** order creation and payment operations accept an `Idempotency-Key` header; repeated requests with the same key return the original result and never create duplicate orders or charges.
- **Payment webhooks:** verify the provider signature (e.g. Stripe `Stripe-Signature`) using a secret from secure configuration, reject unverified or replayed events, and process events idempotently.
- HTTPS only; secrets never in source control.

### Restaurant operations (v1)

Anonymous `GET /api/v1/restaurant`, `/restaurant/opening-hours` and `/restaurant/availability` (all under `/api/v1`). Hours include weekly intervals plus special dates from yesterday onward for overnight carryover. Availability separates physical opening from the active acceptance switch and enabled fulfillment methods. Public responses omit settings revisions.

All `/api/v1/admin/restaurant` routes require **ManageRestaurant**. GET/PUT the base resource for profile and branding; GET/PUT `settings`; PATCH `order-acceptance`; GET/PUT `opening-hours`; GET `special-hours?from=YYYY-MM-DD&to=YYYY-MM-DD`; POST `special-hours`; PUT/DELETE `special-hours/{id}`. POST `provision` is an explicit idempotent setup operation. Branding accepts absolute HTTPS image references, not uploads. Mutations never cancel existing orders.

Settings GET returns `{ version, settings }`. Return both on PUT, or send `{ version, isAcceptingOrders, temporaryClosureMessage }` for PATCH. A stale base64 SQL rowversion returns 409; refetch before retrying. Weekly PUT accepts `{ hours: [...] }` and replaces the whole week atomically. Use `DayOfWeek` numbers 0 (Sunday) to 6 (Saturday) and whole-second local times. Closed entries omit both times. Adjacent intervals are valid; overlaps, duplicate closures and equal start/end times are not. An omitted day has no starts but can receive overnight carryover.

## 11. OpenAPI Documentation

### Cart and promotion API (v1)

`GET /cart` reads the current basket (404 if absent); `POST /cart` creates or restores it. Under `/api/v1/cart`: POST `items`, PUT/DELETE `items/{itemId}`, PATCH `items/{itemId}/quantity`, DELETE `items` (clears basket and coupon), PUT `fulfillment`, POST/DELETE `coupons`, POST `validate`, `accept-price-changes`, `merge`. Item input carries IDs, quantity, explicit selected modifier groups and plain-text instructions, never prices. Fulfillment accepts `orderType` and nullable `requestedFulfillmentAtUtc`. Merge requires a bearer identity with a customer profile. No ownership IDs are accepted.

Use HTTPS. The guest credential is the Secure/HttpOnly/SameSite=Strict `scg-basket` cookie scoped to `/api/v1`; only its SHA-256 hash is persisted. Guests with a legacy cart-only `scg-cart` cookie must access `/api/v1/cart` once before using the delivery quote route. Obtain `X-CSRF-TOKEN` from `GET /api/v1/auth/csrf` before cart writes or a delivery quote (renew after login). Browser Origin must be explicitly trusted. Existing basket mutations require `If-Match` with the returned rowversion/ETag, including merge into an existing destination. A stale mutation returns 409; refetch before retrying. Polling and validation do not extend expiry. Coupon application is rate-limited.

`POST accept-price-changes` takes `{ quoteId }` from the exact displayed quote and the cart revision. Changed catalogue prices or delivery terms invalidate the quote even if the cart rowversion is unchanged. Invalid lines without a current price are excluded from provisional subtotal, not removed; checkout remains blocked. No reservation, order, tax accounting or payment occurs.

### Delivery (v1)

See also [checkout and customer orders](#checkout-and-customer-orders-v1) for final revalidation and placement.

- `POST /api/v1/delivery/check-postcode` accepts `{ postcode }` anonymously. Coverage, configured fee and current operational availability are separate; no cart-specific payable price is returned.
- `POST /api/v1/delivery/quote` accepts `{ postcode, requestedFulfillmentAtUtc? }`. Both public routes are rate limited. Quote uses the current authenticated or secure guest basket and the cart's HTTPS, Origin and antiforgery checks; it does not select fulfillment or refresh expiry. It returns the cart response with delivery fields, reasons and nullable fee/total. No caller-supplied prices or ownership IDs.
- `PUT /api/v1/cart/fulfillment` accepts `orderType`, `deliveryPostcode` (full postcode required for delivery), and nullable `requestedFulfillmentAtUtc`. Collection clears delivery state. To accept a quote for a new selection, save fulfillment first and use its returned quote ID and ETag.
- Admin base `/api/v1/admin/delivery-zones`, `ManageRestaurant` (Administrator only): GET list/detail, POST create, PUT `/{id}?revision=<updatedAtUtc>` edit, PATCH `/{id}/status` with `{ isActive }`.
- Under `/{zoneId}/postcodes`: GET list, POST add, PUT/DELETE `/{postcodeId}`, PUT an array to replace atomically. Entries contain `matchType` (area=1, district=2, sector=3, full=4), `postcodePattern`, `isActive`. Under `/{zoneId}/charges`: GET configuration and PUT `{ chargeAmount, freeDeliveryThreshold, isActive }`. An explicit zero fee is valid; absent active pricing is not free delivery.

`GET /api/v1/offers` exposes explicitly public offers valid at the current UTC instant (inclusive start/exclusive end), never coupon codes. Admin `/offers` and `/coupons` support paged GET, POST, GET/PUT by ID, PATCH `/{id}/status`; `/offers/{id}/products` supports GET and complete PUT replacement. Full edits take `?revision=` with `updatedAtUtc`. Admin lists accept search, active status, offer/discount type and `validAt`. All promotion administration requires **ManageOffers**.

### Checkout and customer orders (v1)

**Step 23 addition:** `GET /api/v1/admin/payments/{id}/balance` requires ManagePayments, scopes the payment to the configured restaurant and disables response caching. It returns decimal `captured`, `refunded`, `reserved`, `remaining` plus boolean `canRefund`. `reserved` excludes successful refunds. This snapshot is not a reservation or guarantee: the existing idempotent refund POST rechecks eligibility and limits under its transaction lock. No write contracts changed.

**Step 14 supersedes the earlier cash-only restriction below.** `GET /api/v1/payments/methods` advertises configured payment methods. Preview and place with Card, then use the returned order's canonical URL. `POST /api/v1/orders/{orderId}/payments/intent` returns the authorized Payment Element secret, publishable key, amount, expiry and provider action when confirmation is possible. Use Stripe-controlled components for confirmation/3DS; do not send card data to this API. `POST .../payments/retry` resumes the same intent; `POST .../payments/cancel` verifies state and attempts cancellation. `GET .../payments/status` reads local status, never marks paid. These use guest order cookie or customer ownership, no-store responses, HTTPS, rate limits and normal antiforgery on POST. Never place secrets in URLs, logs or browser analytics. A zero-value order must use an eligible non-card flow; there is no dedicated free-order payment method.

`POST /api/v1/payments/webhooks/stripe` accepts a signed raw snapshot event (256 KiB limit). No JWT or browser CSRF token is used on this route. Use an account-specific signing secret; Connect and live events are rejected. Configure payment_intent.succeeded, payment_intent.payment_failed, payment_intent.processing, payment_intent.canceled, refund.created, refund.updated, refund.failed and charge.refunded. Unsupported signed events are ignored. Duplicate event receipts and terminal state guards prevent repeated financial transitions.

`ManagePayments` (Admin only): GET `/api/v1/admin/payments` (orderNumber, method, status, refundStatus, from/to, page/pageSize); GET `payments/{id}`, GET/POST `payments/{id}/refunds`, POST `payments/{id}/reconcile`, GET `refunds/{id}`, POST `refunds/{id}/reconcile` under that admin base. Refund creation requires `{ amount, reason }` and an `Idempotency-Key`; supply the remaining amount for a full refund. Browser POSTs require the antiforgery header. No manual paid override or Stripe cash refunds.

1. Select fulfillment on the cart first. `POST /api/v1/checkout/preview` takes `contact` (first/last name, email and phone; omit to use a signed-in customer's profile), `orderType`, nullable `requestedFulfillmentAtUtc`, `paymentMethod`, optional `customerNotes`, and for delivery either `deliveryAddress` (UK country `GB`) or an owned `savedAddressId`, plus optional `deliveryInstructions`. No address lookup or address saving is performed. Both checkout POSTs use the basket's HTTPS, trusted Origin and antiforgery rules and are rate limited.
2. Display the preview's items, prices, issues and estimate. Only a placeable preview includes `checkoutQuoteId` and `quoteExpiresAtUtc`. A price-change notice needs explicit customer confirmation of the displayed checkout quote. Only enabled cash payments can proceed; never submit card details.
3. `POST /api/v1/checkout/place-order` takes `{ checkout: <same input>, checkoutQuoteId }` plus `Idempotency-Key` (1–100 ASCII letters, digits, `.`, `_` or `-`). A new order returns 201 and `Location`. Retry a lost response with the **same body, same key and same owner credential** for a 200 replay. A different request or key for an already converted basket conflicts. On 409 with a `checkout` extension, display the updated preview and obtain confirmation again. Failed attempts do not reserve keys or consume coupons.
4. `GET /api/v1/orders` requires a customer identity. Query parameters: `page` (1-based), `pageSize` (1–100), optional `status`, `from` inclusive and `to` exclusive. `GET /api/v1/orders/{id}` and `GET /api/v1/orders/{id}/status` require the owning customer or the order's guest credential. Guest orders get distinct Secure, HttpOnly, SameSite=Strict cookies scoped to their canonical order paths; use the URL returned in `Location`. The order ID, email and phone are never sufficient. Guest credentials are derived from the cryptographically random basket secret and order ID; only hashes are persisted. Loss, expiry or revocation has no insecure recovery fallback.

### Step 10 uploads and availability


All admin paths below are under `/api/v1/admin`. Send `multipart/form-data` with a `file` part. Products optionally accept `altText`, `displayOrder`, and `isPrimary`; replacement preserves omitted metadata. `ManageMenu`: POST `products/{id}/images/upload`, PUT `products/{id}/images/{imageId}/upload`, existing GET/DELETE product image routes, POST/DELETE `categories/{id}/image`. `ManageRestaurant`: POST/DELETE `restaurant/logo` and `restaurant/banner`. Upload responses include the resource ID, optimized image URL, optional thumbnail, pixel dimensions and WebP size. Existing reference and reordering routes remain available.

`ManageMenu`: GET/PUT `menus/{id}/availability-schedules` and `products/{id}/availability-schedules`. PUT replaces all rows using `{ schedules: [{ dayOfWeek, startTime, endTime, isActive }] }`; an empty array clears restrictions. Use complete whole-second intervals; equal endpoints, overlaps and duplicate intervals are invalid. Staff availability permission does not grant schedule writes.

Public catalogue items remain browsable outside schedule/opening hours. `isAvailable` remains manual stock status; `isCurrentlyAvailable` includes item/variant/modifier and schedule constraints; `isOrderable` additionally includes restaurant ordering eligibility. `availabilityReason` and `availabilityMessage` explain the primary failure, with item failures before restaurant failures. `thumbnailUrl` is null for external/unmanaged images. Future fulfillment evaluation is available through the Application service, not an order endpoint.

### Step 9 product customization (`/api/v1`)

- Anonymous `GET products/{id}` includes `modifierGroups`; `GET products/{id}/modifiers` returns effective groups and product-level orderability. Only active assignments, groups and options are exposed. Unavailable options remain visible but disabled. A required group with insufficient selectable options blocks ordering without hiding the product. Group bounds are inherited unless overridden on the assignment. Single groups have maximum one; required means effective minimum > 0.
- Anonymous `POST products/{id}/validate-customization` accepts `quantity`, optional `productVariantId`, `selectedModifierGroups: [{ modifierGroupId, selectedModifierOptionIds }]`, and optional plain-text `specialInstructions`. If `productId` is supplied it must match the route. Send explicit selections, including any desired defaults: no option is added or substituted automatically. `Customization:MaxQuantity` defaults to 99; `Customization:MaxInstructionsLength` defaults to 1000. Validation failures use field-keyed Problem Details. Preview writes nothing.
- Amounts come from the server: **line total = (selected variant price or base price + sum of selected option prices) × quantity**. Each option can appear once per unit. Preview is not a price reservation; recalculate and revalidate at checkout. Known allergens combine product and selected option warnings, retaining warnings from inactive master records. A direct ingredient takes precedence over a may-contain warning for the same allergen. `hasIncompleteAllergenInformation` flags missing declarations, not a medical assessment or verification certificate.
- `ManageMenu`: `/admin/modifier-groups` list/create, `/{id}` get/update, `/{id}/status`, `/{id}/products`, and `/reorder`. List supports `search`, `isActive`, `selectionType`, `page`, `pageSize`. Nested `/{groupId}/options` supports list/create, detail/update/retire, status and reorder. Full group/option PUT takes `?revision=` equal to the returned `updatedAtUtc`. Single defaults replace the previous default atomically; multiple defaults must fit every effective maximum. Unavailable defaults are not recommended publicly.
- `/admin/products/{productId}/modifier-groups` lists/creates assignments; PUT/DELETE `/{assignmentId}` updates or deactivates; PUT `/reorder` sets display order. POST reuses an inactive assignment; duplicate active assignments conflict. GET/PUT `/admin/modifier-options/{optionId}/allergens` reads/replaces assignments; omit an entry to remove it. Staff may **only** PATCH `/admin/modifier-groups/{groupId}/options/{optionId}/availability` under `ManageProductAvailability`. All other modifier administration requires `ManageMenu`.

### Step 8 catalogue contract (all paths under `/api/v1`)

- Anonymous GET: `menus`, `menus/{id}`, `categories/{id}/products` (direct category only), `products/{id}`, `products/featured?limit=`, `products/search?q=`, `allergens`. Menus contain nested subcategories. Display ordering breaks ties by ID. Search trims `q` (max 120), matches name, description or category name and prioritizes name matches. Page from 1, default size 25, max 100. `Catalogue:FeaturedLimit` defaults to 20 (max 100).
- Visibility requires an active location, menu, every category ancestor, and an active nonarchived product. Sold-out items remain visible. `isOrderable` is product-level, not a promise the restaurant is currently accepting orders. Base price applies when there are no active variants (including retired-only variants). An active selected variant **replaces**, never adds to, base price. Min/max use active available variants; both are null when all active variants are sold out.
- Active primary image wins; otherwise the first active image by display order then ID; otherwise null. `Catalogue:ImageHosts` is an explicit host allowlist for HTTPS URLs. Root-relative paths work without configuration. No fetching or uploading. Allergen warnings distinguish direct and may-contain via `mayContain`. An empty list means **not provided or verified**, never allergen-free. Deactivating a master record does not hide an existing warning. Authorized staff must verify actual assignments before release.
- `ManageMenu`: `/admin/menus`, `/admin/categories`, `/admin/products` support GET list/detail, POST, PUT detail, PATCH `{id}/status`, PUT `reorder`. Categories accept `menuId` and expose `parentCategoryId`; move within a menu via PUT. Menu/category PUT requires `?revision=` equal to the returned `updatedAtUtc` (URL-encode). Slugs are explicit, not regenerated from a changed name. Uniqueness scopes are restaurant/menu/category respectively. Product PUT and variant PUT require `If-Match` containing their returned base64 `version`. Product `DELETE` archives, PATCH `{id}/featured` toggles featuring. No menu/category delete.
- `/admin/products/{productId}/variants` and `/images`: list/create, update by ID, retire/deactivate by DELETE, PUT `reorder`. PUT sets the default variant or primary image. Atomic reorder body: `{ parentId, items: [{ id, displayOrder }] }`. For categories use the parent category ID or menu ID for roots; for products use the category ID. Positions may tie. No order history is deleted.
- `/admin/allergens`: list/create and update by ID, including activation. GET/PUT `/admin/products/{productId}/allergens` reads/replaces assignments; omit an entry to remove it. Only PATCH product and variant `/{id}/availability` use `ManageProductAvailability` (Admin or Staff). All other management routes require `ManageMenu` (Admin).
- Admin product listing accepts `menuId`, `categoryId`, `search`, `isActive`, `isAvailable`, `isFeatured`, `isArchived`, `page`, `pageSize`, `sort`, `descending`. `isArchived=true` selects archived records only; default excludes them. Sort: `name`, `basePrice`, `displayOrder`, `createdAtUtc`, `updatedAtUtc`. Pages return `items`, `pageNumber`, `pageSize`, `totalCount`, `totalPages`.

- OpenAPI document generated by the built-in ASP.NET Core OpenAPI support, exposed in Development.
- Endpoints document request/response types and possible status codes.

## 12. Proposed Endpoint Examples

**Step 21 dashboard reads:** Existing `GET /api/v1/admin/dashboard/summary` requires ViewReports in addition to ManageOrders. `GET /api/v1/admin/dashboard/operations` requires ManageOrders and returns no financial metrics or sales series. Both accept `period=today|yesterday|week|month|custom`; week/month mean trailing 7/30 local calendar dates including today. For custom supply inclusive ISO dates `from` and `through` (1–93 days). Omission preserves legacy operations workload behavior. Date boundaries are converted separately in the configured restaurant zone; queries use `[start,end)`. Submitted counts include orders created in range that reached Pending, even if subsequently cancelled/rejected. AwaitingPayment is separate. Current-currency gross/AOV and daily gross use submitted order creation date; collections use PaidAtUtc, successful refunds use ProcessedAtUtc. Net is collections less confirmed refunds, not profit. The series omits dates without submitted sales. `upcoming` is a current workload indicator, not historical revenue. Latest orders use existing admin orders pagination, not the reporting aggregate.

### Public (customer)

| Method | Route | Purpose |
|--------|-------|---------|
| GET | `/api/v1/menus` | Active menus with categories and products. |
| GET | `/api/v1/products/{id}` | Product details with variants, modifier groups, allergens. |
| POST | `/api/v1/cart/validate` | Validate basket items, customizations, and calculate totals server-side. |
| POST | `/api/v1/orders` | Place an order (idempotent). |
| GET | `/api/v1/orders/{id}/status` | Order status (ownership or guest access token enforced). |

### Administrative (protected)

| Method | Route | Purpose |
|--------|-------|---------|
| GET | `/api/v1/admin/products` | Paged product list with filtering/sorting. |
| POST | `/api/v1/admin/products` | Create product. |
| PUT | `/api/v1/admin/products/{id}` | Update product. |
| GET | `/api/v1/admin/orders` | Paged order list with filtering. |
| PATCH | `/api/v1/admin/orders/{id}/status` | Change order status (validated transitions). |
