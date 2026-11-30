# Step 24 — measured build and source-level performance review

| Metric | Baseline | Final |
|---|---:|---:|
| Release solution compilation | successful, MSBuild duration 5.74 s | successful, elapsed 10.76 s, 0 errors, 3 NU1510 warnings |
| Angular production compilation | 23.783 s | 11.923 s |
| Initial JS + CSS, raw | 501.95 kB | 356.63 kB |
| CLI estimated transfer | 123.09 kB | 95.68 kB |

Initial raw payload dropped **145.32 kB (29%)**. The always-loaded interceptor previously imported Material snackbar synchronously through `Notifications`; it is now imported on first use. Feature routes remain lazy. This verifies bundle composition, not first-paint time or toast UX. Unchanged 500 kB warning threshold; no warning suppression. Times are local builds with differing cache conditions, not benchmarks. NuGet warnings: redundant Microsoft.Extensions.Configuration.{EnvironmentVariables,UserSecrets,Json} references; no dependency changes forced.

## SQL Server / EF

- Read-only LocalDB sample: 30 products, 30 image rows. This fixture is too small to extrapolate restaurant workload. No execution plans, logical reads, latency percentiles, CPU or load measurements collected.
- PublicCatalogue uses no-tracking projections, visible category ancestry, correlated variant min/max, required option counts and first active image. Existing indexes cover category/slug, product/availability, category hierarchy and product/image ordering. Measure aggregate catalogue and paged search separately; do not cache sellability across restaurant schedule changes.
- OrderManagement live/history applies server filters and page limits; count and row retrieval are separate; payment projections and actionability checks may cause repeated seeks. CustomerOrders uses scoped, bounded history and split-query detail; checkout loads named snapshot rows by distinct IDs. Restaurant lock serializes critical placements/refunds: monitor blocking and transaction duration before changing isolation. Provider calls are outside the SQL transaction.
- Existing indexes include restaurant+created, restaurant+status+created, customer+created, order+payment status, active zone charge and unique payment+refund key. Other high-value plans to capture: cart owner/version lookup, refresh token hash, outbox leases, option assignments and exact postcode match. Source mappings are not proof that every deployed index exists.
- **DB recommendation (not DDL):** inspect actual plan for scheduled requested-time ordering; consider `(RestaurantId, RequestedFulfillmentAtUtc, Id)` filtered to scheduled rows only if measured scans/sorts justify its write cost. For coverage, compare current `(DeliveryZoneId, PostcodePattern)` against a pattern-leading active lookup on representative zone volume. Do not duplicate existing indexes, rebuild indexes speculatively, or change schema without a separate reviewed migration.

## Application/media

Read state is root-scoped for cart, SSR is not enabled in the inspected build, checkout and admin operations use non-transfer-cached HTTP. Hub notifications invalidate REST state; board uses bounded paging and timed reconciliation. Review overlapping refreshes under ordinary staff use before optimizing polling. Image processing limits parallel decodes, encoded bytes and decoded pixels; preserves aspect ratio, caps output, provides product thumbnails and immutable WebP URLs. ProductImage uses lazy loading and stops retrying a failed URL. Local directory existence verified, not individual media ownership. No browser timing, viewport, memory profiling, full accessibility or measured SQL improvement claimed.
