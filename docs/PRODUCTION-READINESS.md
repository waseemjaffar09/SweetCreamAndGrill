# Step 24 decision: Not ready for production deployment

**24O.9 visual gate open:** no current ten-viewport, cross-browser or accessibility acceptance. The [responsive report](RESPONSIVE-DESIGN-REPORT.md) distinguishes the unreachable development environment from a product defect.

**24O.6 gate open:** settings persistence/restoration, opening hours, pause/resume enforcement, delivery pricing, role permissions, branding and footer acceptance have no new browser verification. [Preflight evidence](E2E-PHASE-06.md).

Phase 05 expanded run verified menu creation and additional catalogue operations, but not full pricing, media, role enforcement, responsive editor or promotion acceptance. Two QA records remain active in development; no readiness gate closed on partial evidence.

Authenticated Menus, Products and Allergen references now have populated-table evidence. Menu creation remains unverified; no catalogue mutation workflow is signed off.

Phase 05 update: signed-in navigation is partially demonstrated for two catalogue modules. Neither this nor the separate public-menu baseline closes management CRUD, role enforcement, pricing, media or synchronization gates.

**24O.5 catalogue gate remains open.** No authenticated management, role-based write denial, upload/replacement, pricing propagation or archive/cleanup acceptance. The independent public baseline and successful builds are not substitutes. [Phase 05 evidence](E2E-PHASE-05.md).

The follow-up session produced no new runtime evidence (0/28 cases executed). No catalogue readiness status was upgraded.

Latest retry: both role preflights were blocked with the development frontend unreachable. No change to release readiness.

**24O.4 authentication gate remains open.** Customer authentication has browser evidence and five protected reads denied a confirmed Customer (403); these do not verify Staff least privilege or an authorized Admin session. Resolve the scheduled-basket dependency, assess shared auth quota under representative traffic and complete the privileged browser matrix before release. [Evidence and limitations](E2E-PHASE-04.md).

**24O.3 release gate remains closed.** [Browser results](E2E-PHASE-03.md) verify a subset of cart operations, not checkout. Coupon throttling, saved fulfillment, after-hours scheduled purchases, quote expiry, two cash placements, duplicate prevention, SQL persistence and confirmation still need runtime sign-off. No QA order exists for subsequent lifecycle testing.

**24A update:** catalogue placeholder routing has been corrected in source and the Angular production bundle compiled. The remaining catalogue gate is authenticated browser and persistence verification, not removal of badges. Verify every destination and direct refresh, then price, managed upload, assignments, public synchronization and restoration on isolated records. The other Step 24 gates below remain in force.

**Decision basis:** public API, local counts, compiled assets and source controls were sampled; neither a successful build nor seven read-only observations prove end-to-end ordering. No release authorization given. Single Angular application, existing Clean Architecture/database and Pink & White theme retained.

| Area | Evidence | Gate before release |
|---|---|---|
| Customer | Menu aggregate, availability and advertised methods responded; customization validates variants, selection count and supplements server-side. Cart quote distinguishes unknown delivery from zero, uses decimal amounts, discounts, minimums and repricing. Protected quote and owner-bound checkout receipt support replay. | Verify guest and registered browsing, cart merge/restore, variants and unavailable products, coupon precedence, delivery/collection charges, scheduling/DST, price acknowledgement, expired quote and repeat submission on isolated data. |
| Operations | Dashboard, account, users, live/history, settings, zones, cash/refund UI implemented. Receipt uses historical snapshots; transitions use allowed actions/rowversion; cash receipt is explicit. | Complete missing catalogue management, verify staff/admin roles and password changes, both order lifecycles, stale edits, scheduled board, SignalR/outbox convergence and desktop/mobile access. |
| Finance | Stripe implementation intentionally sandbox-only. Runtime sample advertised only cash. No verified sandbox capture, signed webhook, decline, 3DS, refund or reconciliation in Step 24. | Prove provider/account/amount/currency matching, duplicate-event safety, pending recovery and refund ledger in sandbox. Separately approve production card capability and operational reconciliation; keys alone cannot enable live support. |
| Security | See [security review](SECURITY-REVIEW.md). Admin deliberately blocked outside Development. | Approved operator provisioning/MFA/recovery plan, rotate exposed development secrets, verify role/ownership boundaries and safe proxy behavior, review dependency advisories. Do not deploy Development mode. |
| Data/branding | LocalDB sample 30 products, 30 image records, Europe/London. Managed root exists. Previous inventory: 13 managed product photo pairs and banner; photo gaps/held assets and no official logo. Current per-file inventory not verified. | Merchant signs off actual menu, prices, allergens, photographs, legal/contact details, opening hours, delivery coverage and promotional terms. Replace demo address/content; do not infer allergen-free status. |
| UX | Material/Pink & White layout, responsive rules, labelled controls and text notifications exist. Browser-only Angular target; no private SSR output path observed. | Manual keyboard/focus, small screen dialogs, sticky areas and 320–1920px viewport matrix outstanding. Not a WCAG or performance certification. |

## Production configuration checklist (design only; no deployment)

- Production SQL Server and least-privilege app identity, encrypted transport, approved schema upgrade via separate review. No automatic migration or seed/provision flag. Use distinct retired/rotatable credentials, never LocalDB/bootstrap secrets in production.
- Real hostname/TLS, proxy HTTPS forwarding and exact trusted origins; same-origin `/api` and `/hubs/orders`, long polling support, cookie paths and no shared caching of private responses. Verify ready/live probes, safe logs and protected metrics. Keep single-instance hosting until hub scale-out is explicitly designed.
- Configure issuer/audience and strong signing key in a secret manager, persistent protected ASP.NET Data Protection key ring and secure recovery. Document key rotation effects on existing sessions, guest tickets and outstanding quotes.
- Sandbox and production must have separate accounts, webhook endpoint and credentials; no provider secret in Angular. Confirm legitimate event types, reconciliation alerts and operator runbooks. No public live payment activation in this step.
- Put managed media on a durable volume outside binaries/assets, restrict writer ACLs and serve only owned WebP. Alert on disk capacity, upload/cleanup failures, DB health, outbox age/retry exhaustion, unresolved captures/refunds and elevated 5xx. Establish owners and escalation thresholds.

## Backup and recovery recommendation

Set owner-approved RPO/RTO first. Use encrypted SQL full/differential/log backups according to recovery model; back up immutable media plus configuration and protected key ring with access-controlled, versioned retention. Keep credentials in the secure store with independent recovery controls. Coordinate SQL restore point and media snapshot: quiesce administrative media changes/cleanup or retain all object versions spanning the SQL recovery window. Back up the DB schema, receipts and outbox together; a later SQL snapshot paired with older media can produce broken references. Keep an off-host/offline copy, monitor backup age and restrict restore permissions.

**Restore rehearsal (not performed):** restore to a new isolated DB/volume and distinct hostname with provider calls and notification dispatch disabled. Verify integrity, counts, ownership, receipt totals/refund ledger, available media references and thumbnails, and access controls before any replay. Reconcile provider operations independently before enabling dispatch; restoring an old database must not initiate duplicate financial operations. Measure restore time and data loss against targets and document actual outcomes. Never rehearse against the current or production database.

**Residual risk:** no automated unit, integration, or load tests by owner direction; no regression evidence under concurrent placements, role/session changes or provider interruptions. No performance SLA, operational recovery or end-to-end acceptance has been demonstrated. Keep the release blocked until accountable owners record evidence, not just configuration intentions.
