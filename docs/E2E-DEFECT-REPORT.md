# Step 24O.2 — defect report

**24O.9:** Both loopback addresses refused the frontend connection. No rendered UI, confirmed visual defect, change or retest. See [audit preflight](UI-UX-AUDIT-REPORT.md).

**24O.6:** Unreachable development frontend during preflight. No product defect identified, fixed or retested. No authorization, pricing or restoration conclusions from this run.

## Phase 05 (24O.5)

Expanded run isolated the original create interruption to the automation field selector: no write at `field:name`; label-based retest produced 201. No application fix. A group status PATCH returned 409 during cleanup; dependency rules must be checked before interpreting this as a defect. No successful deactivation claimed.

Portal retry: menu workflow interrupted without a captured write response. No matching QA row persisted. The evidence does not distinguish an automation issue from an application failure; do not file a backend create defect on this basis.

Signed-in navigation: four module navigation sequences included 429s and rendered login. Related to the existing auth quota investigation (D-03), but the status-only capture cannot establish which request failed or whether it caused the redirect. Retest using ordinary sidebar transitions and bounded reloads. No limiter, guard or role changed.

Latest retry: localhost port 4200 refused connections; neither role preflight reached the application. This is an environment blocker, not evidence of a catalogue or authentication defect.

Follow-up preflight: runner availability prevented browser execution. This is not a product defect; no new defect, fix or retest was recorded.

No new catalogue defect confirmed, fixed or retested. A redirected unauthenticated Admin browser is expected behavior, not a navigation bug. D-04/D-05 remain relevant to populated customer baskets; restaurant closure is not evidence that a QA product is sold out. [Prerequisites and evidence](E2E-PHASE-05.md).

## Phase 04 (24O.4)

**D-03 follow-up, auth quota usability:** rapid development traffic returned 429 on CSRF, login and registration as well as the previously reported coupon endpoint. Pacing yielded normal registration, explicit sign-in, session restoration and logout. No confirmed bypass; no change to rate/lockout policies. A policy or capacity change requires owner review. **D-04/D-05** remain populated-cart dependencies; no merge defect inferred. Suspected visibility/validation failures disappeared when checked after rendering. No auth application fix claimed. See the [phase-04 ledger](E2E-PHASE-04.md).

## Phase 03 findings (24O.3)

- **D-02 — repeated guest CSRF issuance: Fixed and Retested for the original menu workload.** `core/interceptors/api.ts` and `core/services/guest-csrf.ts` coalesce and reuse the anonymous page's CSRF request token without replaying a write. Angular built (6.208 s); repeated browser menu sequence completed with 72 responses and no CSRF 429. Post-order second basket still unverified.
- **D-03 — coupon throttling: Failed/open.** Two `/cart/coupons` POSTs returned 429 during normal multi-case traffic, including the valid percentage and invalid-code checks. Controller uses the shared `auth` rate-limit policy; precise rejecting limiter not traced. No policy weakened. Fixed-amount application later succeeded. No code change or passing retest for this defect.
- **D-04 — stale draft warning after collection restore: correction applied, retest Blocked.** [Original screenshot](../artifacts/e2e/screenshots/phase-03/collection.png). Scheduled Collection, £0 fee and valid server basket, but checkout disabled with “Confirm your fulfillment selection”. `cart/fulfillment.ts` previously read plain reactive-form values in the parent summary; converted those reads to signals. Angular built (7.777 s). Repeating the populated scenario was blocked at menu setup after closing time; no after screenshot or pass.
- **D-05 — scheduled guest cannot add while closed: correction applied, live retest Failed.** Next-day 15:00 persisted, but burger offered Details instead of Customize. Public catalogue, product details and search evaluated availability with no slot. Updated `ICatalogueService.cs`, `PublicCatalogue.cs`, `CatalogueController.cs`, `menu-api.ts` and `menu-store.ts` to propagate the saved slot to the existing backend evaluator and refresh on slot restoration. Separate API Debug build and Angular production build succeeded. Existing debugged API had not loaded changes; [after build](../artifacts/e2e/screenshots/phase-03/scheduled-menu-retest.png) still showed Details. Restart/apply the new API build before further diagnosis. No bypass of ordering hours.

**Follow-up:** Basket editor also said “Fulfillment saved” for a 05:00 and day +9 collection draft. This is not evidence that an invalid order could be placed. Verify rejection and messaging end-to-end before treating saved drafts as eligible. Full [per-case evidence](E2E-PHASE-03.md).

## D-01 — Drinks category marker reverted to Milkshakes (Fixed and Retested)

- **Reproduction:** At 1440×900, open Drinks and click Slushes. Its section scrolled into view, but Milkshakes kept the current marker. [Before](../artifacts/e2e/screenshots/phase-02/category-before.png).
- **Evidence:** Slushes started at viewport y=226.6; the preceding Milkshakes section still ended at y=194.6. `aria-current` was on Milkshakes.
- **Cause:** `MenuShell` set the clicked section active and focused it, but the IntersectionObserver immediately replaced that selection with the first intersecting section in DOM order.
- **Correction:** Prefer the focused section when it is among the visible sections; otherwise use the original scroll-driven selection. No API, navigation contract or styling change.
- **Retest:** Same viewport, same sections and coordinates, active marker Slushes. [After](../artifacts/e2e/screenshots/phase-02/category-after.png). All menu tabs and six category clicks passed in the full rerun. Angular production build passed.

## D-02 — CSRF token request rate-limited during rapid normal guest traffic (Failed; open)

- **Actual:** `GET /api/v1/auth/csrf` returned 429 on repeated browser runs. The final four-line basket persisted after reload. This execution did not demonstrate a failed write or reproduce a post-checkout second-order workflow; checkout was deliberately out of scope.
- **Evidence:** HTTP statuses in `artifacts/e2e/phase-02/first-retest.txt` and `observations.txt`. No visual defect captured for this response.
- **Source findings:** The client obtains antiforgery tokens for writes and guest refresh. Token issuance and other operations share the `auth` rate-limit policy; there is also an aggregate auth limiter. The responses alone do not identify which limiter rejected the request.
- **Correction:** None. Changing shared authentication throttling or token lifetime/reuse affects security-sensitive paths beyond menu presentation; review policy and per-limiter telemetry before changing it. No limits disabled, no credentials rotated, no automatic write replay.
- **Retest:** 429 remained observable. No further attempts in this phase.

## Coverage and driver notes

- **TC-008 (Blocked, variant only):** No published sold-out size found among 28 orderable products inspected. Sold-out products and modifier choices passed. Do not equate an option disabled by the topping cap with a sold-out size.
- **Runner corrections, not application defects:** Use stable label locators while checking pizza toppings because the unchecked/eligible set changes after each selection. Compare document width with the viewport as an upper bound; a scrollbar can make content narrower. Wait for rendering before comparing preview prices. Targeted pizza and subsequent full browser run passed. No screenshot baseline comparison implied for pages without a reproduced visual defect.
