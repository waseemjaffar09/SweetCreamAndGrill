# Database Design — Sweet Cream & Grill

> Status: **Conceptual design.** The physical schema (columns, data types, indexes, constraints) will be designed and implemented in subsequent development steps.

## 1. Persistence Technologies

Step 15 (`20261127204432_AddOrderManagementAndNotifications`, unapplied) adds `orders.OrderNotifications` with restrictive order FK, unique order/version, filtered pending due-time index, lease, retry count, sanitized failure and processed timestamp. The order's numeric `TrackingVersion` starts at zero for historical rows and advances per event; it is distinct from SQL rowversion used by `If-Match`. `payments.Payments.CashConfirmedBy` and `orders.Orders.CancellationRequestedBy` retain operator IDs. History already supplies transition times, reasons and actors. No previous orders are replayed. A rollback drops outbox/audit data: drain and preserve records before considering downgrade. Monitor unprocessed rows with Attempts at the configured limit; investigate and explicitly requeue with the same event ID. Define archival retention before production.

Step 14 (`20261127203422_AddPaymentGatewayIntegration`, unapplied) preserves existing payment/refund rows. Payment/refund IDs double as durable external operation IDs. Payments gain indexed expiry and reconciliation issue; refunds gain administrator and unique payment/key hash. The existing unique external ID indexes remain. `payments.StripeWebhookEvents` records unique event IDs with type, internal payment ID and UTC processing time, not raw payloads. Checkout receipts track reserved coupon use and definitive release: one unreleased receipt per cart, unique cart/request-key pairs across attempts. Cart locking preserves active-owner uniqueness. Coupon constraints now include reservations; receipt and counters change in the same transaction. Order/history constraints accept `AwaitingPayment=10` without renumbering. Do not downgrade while payment sessions, reservations, or historical status 10 records exist. No client secrets or card details are persisted.

Step 13 migration `20261127202650_AddCheckoutAndOrderPlacement` adds `orders.CheckoutReceipts` and the bigint SQL sequence `orders.CheckoutOrderNumber`. Receipt primary key `OrderId` and unique `CartId` with restrictive FKs enforce one successful conversion per cart. Each receipt records the owner binding, idempotency key and request hashes, optional expiring guest access hash (unique when present), historical merchant details, and promotion/coupon/zone identifiers and labels. Snapshot identifiers do not require later catalogue lookups. Historical orders without receipts are not rewritten. Revocation: clear the receipt's guest access hash; replay cannot reinstate it. Retain the receipt and converted cart for idempotency and audit; define retention policy before production.

Order numbers use a configurable prefix, the restaurant-local calendar date and the next database sequence value padded to at least four digits. The sequence is global, does not reset daily, and permits gaps. Existing restaurant/order-number uniqueness remains in force. Before deployment verify that the prefix and sequence range cannot collide with pre-existing manually assigned numbers. This step did not apply the migration.

Step 12 reuses `delivery.DeliveryZones`, `DeliveryZonePostcodes` and `DeliveryCharges`. Canonical keys distinguish area (`RM`), district (`RM6`), sector (`RM6 4`) and full (`RM6 4AB`) without a new match-type column. Zone/pattern uniqueness is retained. Administrative writes lock the restaurant row through commit, including cross-zone conflict checks and atomic coverage replacement. Bypassing these APIs with direct SQL also bypasses this cross-zone protection.

`20261127201701_AddDeliveryZoneConfiguration` adds nullable `cart.Carts.DeliveryPostcode` (varchar(8)) and `AcceptedDeliveryTerms` (varchar(64)), and makes the zone charge index unique where `IsActive = 1`. No existing business records are rewritten. Before deployment, audit legacy patterns for canonical form, conflicting active assignments, zero durations and duplicate active charges. Existing delivery carts without a postcode require a new fulfillment selection. No migration was applied during Step 12.

Step 11 adds `cart.Carts`, `CartItems`, `CartItemModifiers` and `CartCoupons`. Ownership is mutually exclusive for active carts: CustomerId or hashed guest secret. Filtered uniqueness protects active customer/location pairs and guest hashes. Cart rowversion guards updates including child-only mutations. Each option represents one selection per unit; one coupon slot per basket. Cart-owned children cascade; catalogue, promotion, restaurant and customer references are restricted. Price snapshots and last acknowledged discount are comparison data, not a product price list. Existing offers acquire `IsAutomatic` and `IsPublic`, default false. No historical order tables or redemption counts are changed. Terminal carts need a future retention policy/offline purge; no background cleanup is installed.

Step 10 adds `menu.MenuAvailabilitySchedules` and `menu.ProductAvailabilitySchedules`, each with a generated GUID key, required parent FK, UTC audit timestamps, local weekday, `time(0)` start/end and active flag. Each has a parent/weekday/active index and day/unequal-time constraints. Overlap validation occurs before transactional replacement. Image URLs remain in their original columns: thumbnail keys derive from generated product image URLs. No image blobs or filesystem paths are stored in SQL.

The Step 6 EF model maps GUID Identity accounts and roles to `identity.Users`, `Roles`, `UserRoles`, `UserClaims`, `RoleClaims`, `UserLogins` and `UserTokens` in one application context. `identity.RefreshTokens` stores SHA-256 hashes of random 256-bit secrets, never the raw token. Unique hashes, expiry/family/session indexes and SQL rowversion support lookup and rotation. The nullable unique Customer.IdentityUserId FK restricts account deletion; guest profiles and historical orders do not need an account. Deactivation does not delete data. Registration inserts the customer and role membership in the Identity transaction. **Model only until a reviewed schema migration exists** (see IMPLEMENTATION.md).

- **SQL Server** — relational database.
- **Entity Framework Core** — ORM, entity configurations (Fluent API in `Infrastructure/Persistence/Configurations`), and migrations (`Infrastructure/Persistence/Migrations`).

## 2. Conceptual Modules

### 2.1 Restaurant

| Table | Purpose |
|-------|---------|
| Restaurants | Restaurant identity, contact details, address, branding. Single location initially. |
| RestaurantSettings | Configurable settings: currency, time zone, country, enabled order types, ordering lead times. |
| OpeningHours | Regular weekly opening hours per day and order type. |
| SpecialOpeningHours | Date-specific hours, holidays, and temporary closures. |

### 2.2 Menu

| Table | Purpose |
|-------|---------|
| Menus | Menu definitions (e.g. main menu) with availability. |
| Categories | Menu sections/categories; supports subcategories via a self-reference. |
| Products | Sellable items, including meal deals/combos; description, base price, availability, featured flag. |
| ProductImages | Images for products with display order. |
| ProductVariants | Sizes/variants with their own price (e.g. 10"/12" pizza). |

### 2.3 Product Customization

| Table | Purpose |
|-------|---------|
| ModifierGroups | Reusable groups (e.g. "Choose your sauce") with required flag and min/max selections. |
| ModifierOptions | Options within a group, with additional price and availability. |
| ProductModifierGroups | Links products to modifier groups, with display order. |

### 2.4 Allergens

| Table | Purpose |
|-------|---------|
| Allergens | Allergen reference list (e.g. the 14 UK major allergens). |
| ProductAllergens | Allergens contained in a product. |
| ModifierOptionAllergens | Allergens contained in a modifier option. |

### 2.5 Customers

| Table | Purpose |
|-------|---------|
| Customers | Customer profile; optionally linked to an Identity user (registered) or guest. |
| CustomerAddresses | Saved delivery addresses for a customer. |

### 2.6 Ordering

| Table | Purpose |
|-------|---------|
| Orders | Order header: order number, type (delivery/collection), ASAP/scheduled time, status, totals, customer and address snapshot. |
| OrderItems | Ordered products with variant, quantity, unit price snapshot, special instructions. |
| OrderItemModifiers | Selected modifier options per order item, with price snapshot. |
| OrderStatusHistory | Audit trail of status changes with UTC timestamps and acting user. |

### 2.7 Delivery

| Table | Purpose |
|-------|---------|
| DeliveryZones | Named delivery areas with minimum order amount. |
| DeliveryZonePostcodes | Postcodes / postcode districts covered by a zone. |
| DeliveryCharges | Charge rules per zone (e.g. flat fee, order value thresholds). |

### 2.8 Payments

| Table | Purpose |
|-------|---------|
| Payments | Payment attempts per order: provider (Stripe proposed), provider reference, amount, status. No card data stored. |
| Refunds | Full or partial refunds against a payment. |

### 2.9 Promotions

| Table | Purpose |
|-------|---------|
| Offers | Deals/promotions with discount type, value, validity period, and conditions. |
| Coupons | Promotional codes linked to an offer, with usage limits. |
| OfferProducts | Products an offer applies to. |

### 2.10 Identity

- ASP.NET Core Identity users and roles (e.g. Administrator, Staff, Customer).
- User–role relationships (Identity `UserRoles`).

## 3. Conceptual Relationships

```
Restaurants 1 ── 1 RestaurantSettings
Restaurants 1 ── * OpeningHours
Restaurants 1 ── * SpecialOpeningHours
Restaurants 1 ── * Menus
Restaurants 1 ── * DeliveryZones
Restaurants 1 ── * Offers

Menus       1 ── * Categories
Categories  1 ── * Categories          (parent / subcategory)
Categories  1 ── * Products
Products    1 ── * ProductImages
Products    1 ── * ProductVariants
Products    * ── * ModifierGroups       (via ProductModifierGroups)
ModifierGroups 1 ── * ModifierOptions
Products    * ── * Allergens            (via ProductAllergens)
ModifierOptions * ── * Allergens        (via ModifierOptionAllergens)

Identity Users 1 ── 0..1 Customers
Identity Users * ── * Roles             (via UserRoles)
Customers   1 ── * CustomerAddresses
Customers   1 ── * Orders               (nullable for guest orders with contact snapshot)

Orders      1 ── * OrderItems
OrderItems  * ── 1 Products / 0..1 ProductVariants
OrderItems  1 ── * OrderItemModifiers
OrderItemModifiers * ── 1 ModifierOptions
Orders      1 ── * OrderStatusHistory
Orders      * ── 0..1 DeliveryZones
Orders      * ── 0..1 Coupons
Orders      1 ── * Payments
Payments    1 ── * Refunds

DeliveryZones 1 ── * DeliveryZonePostcodes
DeliveryZones 1 ── * DeliveryCharges

Offers      1 ── * Coupons
Offers      * ── * Products             (via OfferProducts)
```

## 4. Database Design Rules

- Use appropriate primary and foreign keys for every table.
- Use `decimal` with explicit precision for monetary amounts (e.g. `decimal(18,2)`).
- Never use floating-point values for monetary calculations.
- Use UTC for transactional timestamps.
- Evaluate restaurant business hours (opening hours, special hours, scheduled order slots) using the configured restaurant time zone (default Europe/London), including daylight saving transitions.
- Use appropriate indexes and uniqueness constraints (e.g. unique order numbers, unique coupon codes, unique postcode per zone).
- Use soft deletion only where required (e.g. menu data referenced by historical orders); otherwise prefer deactivation via an active flag.
- Maintain historical order and payment records; never delete them.
- Store product names, variant names, selected modifiers, unit prices, discounts, and applicable taxes as order snapshots.
- Historical orders must remain unchanged when menu prices are updated.
- Support concurrency control where required (e.g. row versions on orders, product availability, and settings).
- Maintain referential integrity.
- Do not hardcode restaurant data; menu, pricing, delivery, and opening hours are stored as data.
- Never store card data; store only payment provider references.
- Store secrets and connection strings outside source control.

## 5. Scope

Domain entity classes were implemented in Step 3 (see section 7). SQL scripts, DbContext classes, table mappings and migrations are planned for Step 4 — see [IMPLEMENTATION.md](IMPLEMENTATION.md).

## 7. Implemented Domain Model (Step 3)

Implemented in `src/SweetCreamAndGrill.Domain`. Not yet persisted (no EF Core mapping).

### 7.1 Entities and Relationships

| Module | Entities | Relationships |
|--------|----------|---------------|
| Restaurants | Restaurant, RestaurantSettings, OpeningHour, SpecialOpeningHour | Settings/hours reference `RestaurantId`. |
| Menus | Menu, Category, Product, ProductImage, ProductVariant | Menu → Category (optional `ParentCategoryId`) → Product → Images/Variants. |
| Customization | ModifierGroup, ModifierOption, ProductModifierGroup | Reusable group (per restaurant) → options; assigned to many products via ProductModifierGroup. |
| Allergens | Allergen, ProductAllergen, ModifierOptionAllergen | Many-to-many with `MayContain` flag. |
| Customers | Customer, CustomerAddress | Customer → addresses; optional independent `IdentityUserId`. |
| Delivery | DeliveryZone, DeliveryZonePostcode, DeliveryCharge | Zone → postcode patterns, charges. |
| Orders | Order, OrderItem, OrderItemModifier, OrderStatusHistory | Order aggregate owns items, item modifiers and history. Optional `CustomerId`. |
| Payments | Payment, Refund | Payment (by `OrderId`) aggregate owns refunds. |
| Promotions | Offer, Coupon, OfferProduct | Offer → coupons, eligible products. |

Value objects: `Money` (decimal, ISO 4217 code, 2 dp AwayFromZero rounding) and `Address` (UK-friendly, ISO 3166-1 alpha-2 country). Enums use explicit numeric values for persistence stability. Identifiers are `Guid`; audit timestamps are UTC `DateTimeOffset`.

### 7.2 Aggregate Boundaries

- **Order**: OrderItems, OrderItemModifiers and OrderStatusHistory are modified only through `Order` methods.
- **Payment**: Refunds are created and transitioned only through `Payment` methods.
- Other entities reference each other by identifier only (no bidirectional navigation properties).

### 7.3 Business Rules

- Prices, charges, thresholds and minimum amounts cannot be negative. Archived products cannot be changed or reactivated; inactive, unavailable and archived are distinct states.
- A variant price replaces `Product.BasePrice`.
- Modifier groups: min ≥ 0, max > 0, max ≥ min, single-selection max ≤ 1; `IsRequired` = min > 0. Product overrides are validated against the group's selection type.
- `ModifierTotal = Σ(option price × qty)` per unit; `TotalPrice = (UnitPrice + ModifierTotal) × Quantity`; `Subtotal = Σ TotalPrice`; `TotalAmount = Subtotal − DiscountAmount + DeliveryCharge`. Prices are tax-inclusive; `TaxAmount` is informational and never added.
- Discount cannot exceed subtotal; totals cannot be negative; collection orders cannot have a delivery charge; delivery orders need an address before submission; submission requires items and an order number.
- Orders are editable only in Draft. Order details (names, prices) are historical snapshots.
- Status transitions: Draft→Pending; Pending→Accepted/Rejected/Cancelled; Accepted→Preparing/Cancelled; Preparing→ReadyForCollection (collection) or OutForDelivery (delivery); ReadyForCollection/OutForDelivery→Completed. Rejected, Cancelled, Completed are terminal. Every change (including initial Draft) adds an OrderStatusHistory entry.
- Refunds must be > 0 on captured payments; the sum of pending, processing and succeeded refunds cannot exceed the payment amount.
- Percentage discounts are 0–100; fixed discounts ≥ 0; offer end cannot precede start; coupon codes are required (normalised uppercase); usage count ≥ 0 and ≤ maximum.

### 7.4 Design Adjustments

- `Order.OrderNumber` is nullable until assigned by a future application service; it is required to submit.
- Order monetary values are stored as `decimal` plus the order's `CurrencyCode`; `Money` is used for payments and calculations rather than duplicating amounts.
- `SelectedModifier` is an input record (not persisted) used when adding order items.
- `Payment.Refunds` collection added to enforce aggregate refund limits.

### 7.5 Known Limitations (future steps)

- Category cycle/cross-menu hierarchy detection, special-hour override precedence, postcode matching, modifier-group-to-product assignment validation during ordering, coupon usage concurrency, customer eligibility and a full promotion engine are Application/Infrastructure responsibilities.
- Concurrent refund requests must be serialised transactionally in persistence.
- Cancellation/refund policy after acceptance, VAT calculation and delivery preparation policy are undecided.
- Nested modifiers, meal upgrades and combo selections are not implemented.

## 6. Open Questions

- Whether VAT is included in menu prices or calculated separately (affects tax snapshot fields).
- Postcode matching granularity for delivery zones (full postcode, sector, district) or distance-based zones.
- Data retention period for customer and order data (UK GDPR).
