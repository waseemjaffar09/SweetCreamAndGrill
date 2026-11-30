# Step 24O.2 — browser execution report

**24O.9:** Public browser preflight blocked; zero pages or viewport scenarios reviewed. [Audit](UI-UX-AUDIT-REPORT.md) · [viewport matrix](RESPONSIVE-DESIGN-REPORT.md).

**24O.6:** Browser preflight blocked before application access. Both loopback addresses refused port 4200. Zero of 30 numbered workflows exercised; no configuration changed. [Per-case ledger](E2E-PHASE-06.md).

**Expanded Phase 05 run:** [TC-058–085 outcomes, IDs and remaining cleanup](E2E-PHASE-05.md#expanded-execution--qa-e2e-1795997714363). Menu creation verified; 27 cases still incomplete. Two active QA records require cleanup. Do not combine counts from historical retries.

**24O.5 portal workflow retry:** 2 partially exercised and Blocked (TC-058/059), 26 Not Executed. Three populated modules captured; required menu name feedback appeared, but no successful creation was observed. Zero matching QA menu rows on scoped SQL verification. [Results and screenshots](E2E-PHASE-05.md#portal-workflow-retry--authenticated-incomplete).

**24O.5 signed-in checkpoint:** TC-058 partially exercised, Blocked. Menus and Categories survived reload; four later modules landed on login with 429 responses in their sequences. The public menu rendered independently. [Evidence and limitations](E2E-PHASE-05.md#signed-in-navigation-evidence).

**Latest 24O.5 retry:** both isolated MCP preflights returned no usable browser evidence; TCP port 4200 refused the connection. TC-058–085: **28 Blocked**, 0 executed. [Latest retry](E2E-PHASE-05.md#latest-retry--local-frontend-unreachable).

**24O.5 follow-up:** 0 executed; TC-058–085 **Not Executed** (Playwright MCP unavailable in the session). No new builds, screenshots, QA fixtures or cleanup. See the [follow-up entry](E2E-PHASE-05.md#follow-up-execution-request--tooling-preflight-only); the 28 blocked results below are historical.

**24O.5 — [Admin catalogue execution ledger](E2E-PHASE-05.md).** 28 blocked; 0 passed or failed. TC-058 attempted only to the sign-in prerequisite. Public catalogue and existing managed-file checks succeeded separately. API Debug and Angular production (6.874 s) builds passed, not catalogue acceptance. No records created.

**24O.4 — [Authentication and account execution ledger](E2E-PHASE-04.md).** Registered customers, public auth surfaces and a read-only Customer authorization matrix were exercised on development only. No privileged session or dashboard verification; authentication test coverage is not complete.

**Subsequent execution — 24O.3:** [Cart and checkout scenario-by-scenario report](E2E-PHASE-03.md). Six passed, two failed, sixteen blocked (seven partially exercised). Zero QA orders. Phase 02 results below are historical, not checkout evidence.

**Scope:** Customer menu through basket only. All eleven scenarios exercised. **9 Passed, 1 Fixed and Retested, 1 Blocked** (one availability subcase). A separate intermittent CSRF 429 remains open; this is not a clean runtime-error sign-off.

**Environment:** Existing ASP.NET Core Debug process and Angular `https://localhost:4200/menu`. Read-only LocalDB session metadata linked the running API PID to `SweetCreamAndGrillDb` on `(localdb)\MSSQLLocalDB`. Registered Playwright MCP launched over stdio in isolated Chrome. The local certificate chain was untrusted; only the ephemeral localhost browser run used a certificate exception. No persistent trust or configuration change. No mocks, reseeding, checkout, payment, unit tests or changes to existing orders.

All screenshot names below are in [phase-02](../artifacts/e2e/screenshots/phase-02/). Machine observations, including the initial run and targeted retests, are in [phase-02 driver/evidence](../artifacts/e2e/phase-02/). For rows without a defect, root cause/correction are not applicable; results are from the final run unless noted.

| ID | Expected | Actual | Status | Defect / correction / retest | Screenshot |
|---|---|---|---|---|---|
| TC-001 | Public identity, opening status, banner, photos, categories | Sweet Cream & Grill, open for orders, opening hours and configured development address. Banner natural width 1190px; seven loaded product photos at sampling plus accessible fallbacks. Eight Hot Food category buttons. | Passed | Guest startup HTTP diagnostics below; catalogue rendered. | menu-desktop.png |
| TC-002 | Each tab changes products; selected category scrolls and remains marked | Hot Food, Sweet Food and Drinks rendered their own lists. Clicked two categories per tab. Slushes originally showed Milkshakes as current; identical scroll geometry after correction showed Slushes current. All six final clicks had `aria-current=location`. | Fixed and Retested | D-01: observer selected first visible section; prefer the explicitly focused section while visible. Targeted and full browser retests passed. | category-before.png, category-after.png |
| TC-003 | Burger/Pizza results, no-match state, clear and single focus indicator | Eight burger and four pizza matches; unmatched string returned no cards and a clear no-match message. Clear restored the selected Drinks catalogue (three sections). Inner outline `none`, wrapper outline `solid`, no wrapper box shadow. | Passed | None | search-results.png |
| TC-004 | Simple item quantity and price reflected in basket | Regular Fries £2.49 × 2, £4.98 preview and server line. Header count 2. | Passed | Price checked after render. | fries.png |
| TC-005 | Actual modifier rules, extras and server price | Double Smash Burger £7.99 + Extra Cheese £0.50 + Mayonnaise £0 + Regular Fries and Drink £2.50 = £10.99 in preview and persisted line. Actual groups were optional (0–4, 0–2, 0–1); no required burger group to manufacture. | Passed | None | burger-customization.png |
| TC-006 | Size, required crust, topping cap, quantity and price | Sizes £7.99/£10.99/£13.99. Selected 15-inch, Stuffed Crust and five toppings. Exactly one required crust selected; sixth topping disabled. £21.49 × 2 = £42.98 in preview and API line. | Passed | Runner locator race fixed using stable option labels; targeted response HTTP 200 and full run succeeded. No product fix. | pizza-customization.png |
| TC-007 | Change shake size and extras; add | Oreo Milkshake went from Regular £4.99 to Extra Large £6.99 with Whipped Cream, final preview and server line £7.49. | Passed | None | milkshake-customization.png |
| TC-008 | Unavailable products, options **and variants** cannot be bought | Triple Smash Burger and Chocolate Fudge Brownie showed Sold out and disabled Add. Chocolate Pieces was visibly sold out and disabled on two waffles and one cookie dough. Inspected 28 distinct orderable product dialogs; no sold-out size found. | Blocked | Product and modifier checks passed. Variant subcase requires an existing published item with an unavailable size. No catalogue modifications. | No dedicated screenshot; pizza-availability.txt and observations.txt |
| TC-009 | Header, sidebar, persisted line choices/quantities and authoritative subtotal agree across refresh | Count 6; four lines £4.98, £10.99, £42.98, £7.49. Server subtotal £66.44. Same lines, choices, count and subtotal after reload; header Basket 6. | Passed | D-02 observed on guest initialization; basket persistence itself passed. | populated-basket.png |
| TC-010 | Desktop controls and cards laid out without collisions or duplicate focus | 1440×900, visible sidebar, both methods and product grid; burger dialog content padding 20px 24px 0px, separate 44px footer controls. Layout/screenshot and focus evidence, not a pixel-golden comparison. | Passed | None | menu-desktop.png, burger-customization.png, search-results.png |
| TC-011 | Mobile navigation, cards, modal, basket bar and usable controls | 390×844, header/banner/categories and basket bar visible. Sampled menu/category buttons 44px tall; basket bar 67px. Document scroll width 375px (fits viewport); mobile modal quantity controls side by side and Add below, nonintersecting measured bounds. | Passed | Initial runner wrongly treated narrower content as overflow; corrected assertion and reran. | menu-mobile.png, mobile-customization.png |

**Runtime:** Final instrumented run captured 107 API responses. HTTP 401 guest refresh and HTTP 404 initial cart read are consistent with a fresh guest without a session or basket. A CSRF GET also returned 429; see [defect report](E2E-DEFECT-REPORT.md). Navigation/reload produced aborted requests including dev chunks and one CSRF read. No uncaught browser `pageerror` or HTTP 5xx in the collected final evidence. No correlated backend exception trace was available; this is not proof of zero server exceptions. No private tokens, user profiles or response headers were included in the report.

**Build:** Angular production build succeeded after the category change (11.463 seconds). Verification stopped at the basket.
