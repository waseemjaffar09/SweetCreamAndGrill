# 24O.5 — Admin catalogue management

## Expanded execution — QA-E2E-1795997714363

[Per-action browser evidence, write responses, identifiers and cleanup](../artifacts/e2e/phase-05/full-1795997714362.json) · [independent public observation](../artifacts/e2e/phase-05/QA-E2E-1795997714363-public.json) · [screenshots](../artifacts/e2e/screenshots/phase-05/) (filter by this run's prefix). Prior run `full-1795997528320.json` stopped at the first dynamic form control on create, but continued independent checks. Corrected the **driver**, not the application, to use accessible labels and repeated it. Both authenticated browser runs targeted the live, PID-checked development LocalDB. No unit tests, application builds, SQL writes, checkout or migrations. Only driver scripts and QA documentation changed. No product defect fixed or retested.

The runner records partial actions conservatively; the following manual assessment considers the full acceptance criteria. Preconditions/expectations in the scenario ledger below apply. **1 Passed, 27 Blocked (including unexercised dependency cases), 0 Failed, 0 Fixed and Retested.** A browser interaction with the prerequisite screen is not execution of an upload, basket or pricing assertion.

| TC | Status | Actual result / outstanding verification |
|---|---|---|
| 058 | Blocked | All six populated-list routes opened and captured. Controls/roles and direct refresh not exhaustively verified. |
| 059 | Passed | Required-name feedback, POST 201 with ID, unique menu visible, edited same ID afterward; SQL confirmed persisted menu and its inactive final state following cleanup. |
| 060 | Blocked | PUT 204, reload and persisted description; SQL showed display order 9501. Rename and explicit duplicate count not tested. |
| 061 | Blocked | Used status controls; no paired public visibility or historical order assertion. |
| 062 | Blocked | QA category POST 201, PUT 204 under selected QA menu. No complete public placement check. |
| 063 | Blocked | QA subcategory POST 201 with selected parent and observed parent label. No cycle rejection or public hierarchy check. |
| 064 | Blocked | QA product POST 201; later edit and public card observed. No full validation matrix. |
| 065 | Blocked | Edited QA product description/order; PUT 204. No full reload/duplicate assertion. |
| 066 | Blocked | Base price changed to £8.99, PUT 204 and stored-price label checked. After adding variants independent public card showed £6.99, not proof of basket repricing. |
| 067–070 (each) | Blocked | QA product Images tab reached; no approved local demo photographs identified. No upload/replacement/multi-image/removal, rejection test or new physical file verified. |
| 071 | Blocked | Three complete variant price writes (201); £6.99 on public card. Customer variant selection/replacement arithmetic not exercised. |
| 072 | Blocked | Created required single-select group (201), edited description (204); not all configuration/persistence checks exercised. |
| 073 | Blocked | Free and paid options created (201 each); availability and editing not fully exercised. |
| 074 | Blocked | Assignment POST 201. No second-product reuse or authoritative customized basket. |
| 075 | Blocked | Group editor reached; bound-control inspection did not complete. Negative selection matrix not executed. |
| 076 | Blocked | Sold-out and restore workflows exercised; sold-out label observed. No basket restriction verification. |
| 077 | Blocked | Feature and unfeature actions exercised; featured label observed. Public featured section not checked. |
| 078 | Blocked | Reference list and QA product declaration dialog reached; missing-information notice observed. No assignment round trip. |
| 079 | Blocked | Order promotion and coupon POST 201 each. Not all limits/dates verified after reload. |
| 080 | Blocked | No populated separate QA basket to exercise coupon eligibility. |
| 081 | Blocked | QA parent/child observed; no sibling reorder or comparison. Business rows not reordered. |
| 082 | Blocked | No-match, reset and refresh on six lists; product pagination exercised. No multi-page evidence for the other lists or delayed-response race check. |
| 083 | Blocked | QA product archived; menu, categories and offer deactivated. Group and coupon remained active (see below); historical references not checked. |
| 084 | Blocked | Separate browser found QA menu and one QA product card. No QA photo, customized basket, price-change or stock transition observed by that browser. |
| 085 | Blocked | Six list pages × six viewport widths: no measured document overflow. Desktop/mobile screenshots taken. Editor tabs/dialogs and other visual criteria not fully covered. |

**Remaining cleanup:** exact-ID read-only SQL confirmed active QA coupon `03228fd3-df77-45f6-ae5c-61ee5683d074` and group `29a73d15-06c3-4ea8-9443-690b43519086`. Offer is inactive. Coupon cleanup recorded a list GET but no status PATCH; group deactivation returned HTTP 409. No shared configuration or SQL row was forcibly changed. QA children (three variants, two options, one assignment) were not separately removed. Use authorized portal operations to inspect dependencies before retiring them. No live order created. Authorization matrix and production-readiness gates remain open.

## Portal workflow retry — authenticated, incomplete

The operator signed in privately. The separate public baseline and the live LocalDB check below also ran. [Portal observations](../artifacts/e2e/phase-05/catalogue-1795997151665.json). **2 cases partially exercised, 0 passed, 0 confirmed application failures, 2 Blocked, 26 Not Executed.** No application change, build or defect retest. The earlier scenario table describes the preconditions/expected results; the following supersedes its actual results for this attempt.

| Case | Expected → actual | Status | Defect / retest / screenshot |
|---|---|---|---|
| TC-058 | Six navigable modules with working controls → verified loaded tables for Menus (3), Products (20), Allergen references (14). Search and status controls present and edit actions equaled row counts. Earlier signed-in Categories observation: 15 rows. No usable observation for Categories, Modifiers or Promotions in this retry. No functional filter or pagination pass. | Blocked | No confirmed defect; no fix/retest. [Menus](../artifacts/e2e/screenshots/phase-05/1795997151666-menus.png), [Products](../artifacts/e2e/screenshots/phase-05/1795997151666-products.png), [Allergens](../artifacts/e2e/screenshots/phase-05/1795997151666-allergens.png). |
| TC-059 | Required-field feedback and successful creation → missing-name feedback displayed. No successful POST status or ID captured. Read-only SQL scoped to the exact generated name, edited name and slug found zero rows. No evidence that the server received or rejected the create. | Blocked | Runner did not identify the failing action. No application defect attributed; no create screenshot or passing retest. |
| TC-060–085 (each) | See individual expectations below. No persisted QA menu, dependent QA records or further independent acceptance actions in this run. | Not Executed | No product defect, fix, retest or screenshot for these scenarios. |

Only attempted name: `QA-E2E-Menu-1795997151666`; no persisted fixture or ID, so no database cleanup required. Two driver files were involved (`preflight.cjs` and `catalogue-run.cjs`); both passed Node syntax checks. Improve the runner's sanitized per-action diagnostics before another mutation attempt. No passwords, cookies or bearer tokens are needed for that investigation.

## Signed-in navigation evidence

[Authenticated browser observations](../artifacts/e2e/phase-05/admin-navigation.json) supersede the earlier sign-in blocker for TC-058. Dashboard access was observed. Menus and Categories retained their headings and routes after direct navigation and refresh, with no exact “Coming Soon” label. Categories showed 15 table rows both times. Menus had zero rows when the heading appeared; the runner did not wait for table completion, so this is not evidence that the database has no menus. Products, Modifiers, Allergens and Promotions landed on `/admin/login`; each request sequence included HTTP 429. Response paths were not recorded, so the exact rejecting endpoint and cause of redirect remain unconfirmed. TC-058 **Blocked** after partial execution, not passed. No role write-denial assertion, application fix or passing retest.

A subsequent preflight confirmed five API process sessions in development LocalDB `SweetCreamAndGrillDb`. Separate public browser: 24 cards, seven loaded managed photos, restaurant closed ([observation](../artifacts/e2e/phase-05/customer-preflight.json)). These are not QA product, pricing or synchronization results. TC-059–085 have no new completed results at this checkpoint. Managed upload storage was not reverified.

## Latest retry — local frontend unreachable

Ran the existing `artifacts/e2e/phase-05/preflight.cjs` separately with `admin` and `customer`, using the `.mcp.json` Playwright registration. Both reported `No usable browser evidence: Browser prerequisite check unavailable`. A separate TCP connection to `127.0.0.1:4200` was refused. No process named `SweetCreamAndGrill.API` was found; this alone does not exclude a differently hosted API. The current database target was not verified. No substitute services were started.

For every case in the ledger (TC-058–085), the latest actual result is **Blocked** before the application workflow: neither portal was reachable at the required frontend address. Same per-row preconditions and expectations as below. 0 executed, 0 passed, 0 failed, 28 blocked. No defect ID, fix, retest or new screenshot. Neither application was built; no data or files were created through the portals. Earlier screenshots and storage observations are historical. Resume with the local frontend listening, a running Debug API confirmed against the isolated database, and private sign-in in the Admin browser.

## Follow-up execution request — tooling preflight only

The requested Playwright MCP browser was not exposed in the follow-up session. Approval for a limited Visual Studio browser preflight was not received. No browser opened and no current authentication or database isolation check was performed. For **each of TC-058 through TC-085**, the preconditions and expected results are listed in the ledger below; the follow-up actual result is **Not Executed** (runner unavailable). No defect ID, application change, retest or screenshot applies to any follow-up case. Totals: 0 executed, 0 passed, 0 failed, 28 not executed. Neither application was built. No QA data or files were created; nothing to clean up. Resume with an available browser runner and private manual operator sign-in. Results below belong to the earlier run only.

**Gate: authenticated Admin unavailable.** An isolated registered Playwright MCP browser requested `/admin/dashboard`. After Angular finished initializing, the operator login form appeared. No designated operator sign-in was available; the owner was offered manual sign-in in that window. The requested URL before the guard finished was not treated as dashboard access. No privileged requests, credential searches, session copying or changes to roles were used to get around this prerequisite.

The running Debug API was connected to development LocalDB `SweetCreamAndGrillDb`. In a **separate** isolated browser, `/menu` rendered 24 product cards and seven loaded managed images and reported “Currently closed · Opens Mon 12:00.” This was a public baseline, not an authenticated customer test or an admin-to-customer synchronization pass. Phase 02's category correction did not resolve its sold-out variant fixture; phase 03's saved-collection and after-hours scheduled-menu corrections still lacked passing live checkout retests. Phase 04 proved five Customer-role **read** denials, not catalogue **write** denial or Staff permissions. Neither the closed restaurant nor a login page is evidence that a module or product is unavailable due to its own status.

**Evidence:** [masked operator sign-in](../artifacts/e2e/screenshots/phase-05/admin-sign-in-required.png), [public baseline](../artifacts/e2e/screenshots/phase-05/public-menu-baseline.png), [preflight driver and observations](../artifacts/e2e/phase-05/). No management-page screenshots, before/after screenshots, or QA product screenshots exist for this run.

## Scenario ledger

For **every row**, the prerequisite is an authorized development Admin session. Subsequent scenarios also require the listed QA fixture. Status is **Blocked**, not Failed: the application behavior could not be exercised. Common blocker is unavailable manual authentication, not a confirmed application defect. Defect ID, product files modified, correction and retest: **none**. The sign-in screenshot above documents the common prerequisite only. No screenshot is attributed to an unreached surface.

| TC | Additional precondition and expected observation | Actual result |
|---|---|---|
| 058 | Admin → navigate, reload and inspect live catalogue modules | Dashboard entry attempted; stopped at sign-in. No module inspected. |
| 059 | Menu editor → validate and persist new ordered active menu | No authorized editor or QA menu. |
| 060 | QA menu → edit same record and reload | No menu ID to edit. |
| 061 | QA menu → deactivate/activate and compare public visibility | No status change or historical-order check. |
| 062 | QA menu → create/edit assigned category | No QA category created. |
| 063 | QA parent category → hierarchy, ordering and invalid-parent rejection | No parent or subcategory fixture. |
| 064 | QA category → validate and create product | No editor reached, slug or price submitted. |
| 065 | QA product → edit and preserve ID | No QA ProductId. |
| 066 | QA product and basket → reprice, validate existing basket | No prices changed or baskets repriced. |
| 067 | QA product + approved photo → upload, inspect reference/thumbnail | Existing managed photo verified separately below; no upload or validation performed. |
| 068 | QA image → replace, preserve on failure, verify cache/lifecycle | No replaceable QA image. |
| 069 | Multiple QA images → order, set primary/alt and reload | No QA images uploaded or reordered. |
| 070 | QA image → remove through confirmation and verify fallback | No image or file removed. |
| 071 | QA pizza → create/order/edit variants and verify replacement price | No QA pizza or variant created. |
| 072 | QA modifier group → create/edit cardinality and activity | No group created. |
| 073 | QA group → create/edit free, paid, default and unavailable options | No options created. |
| 074 | QA product + group → assign/reuse and verify customized basket | No assignment or basket write. |
| 075 | QA configurations → valid/invalid selections enforced by UI/API | No controlled fixtures; no invalid checkout attempted. |
| 076 | QA product in basket → sold-out and available transitions | Fresh public menu reported restaurant closed; no product-level transition performed. |
| 077 | QA product → toggle featured and verify public section | No featured change. |
| 078 | QA product/option → contains, may-contain and unverified labels | No assignment made; standard reference records untouched. |
| 079 | QA promo editor → persist unique supported discount | No QA promotion created. |
| 080 | QA coupon + basket → eligibility, expiry, stacking and removal | No QA code applied. Phase 03 results not substituted. |
| 081 | Multiple temporary siblings → reorder and verify both views | No ordering of any QA or business record changed. |
| 082 | Populated authorized lists → search, filters, reset, asynchronous results, pagination | No administrative list reached or page count established. |
| 083 | QA records → archive/deactivate and preserve references | No records archived. Historical orders untouched. |
| 084 | QA product, image, variant, group, two sessions → propagate changes, reprice and restrict | Only separate public baseline obtained; no end-to-end synchronization exercised. |
| 085 | Authenticated catalogue/editor surfaces → six-viewport acceptance | No protected surface rendered. Login screenshot is not an admin layout pass. |

## Managed storage and authorization

One public product WebP fetched through `/api/media/` matched the local file's SHA-256 digest; its paired `-thumb.webp` existed. Observed directory: `%LOCALAPPDATA%\SweetCreamAndGrill\images` (outside Angular assets and DevelopmentImages). This verifies **existing media serving only**, not the upload, permanent storage of a newly uploaded photo, replacement, cleanup or invalid-file rejection. Source review: `LocalImageStorageService` generates names, accepts only the managed naming pattern, rejects linked paths, and uses create-new; configured formats JPEG/PNG/WebP, 10 MB limit. No unsafe filename, malformed upload or large-file request was sent. No conclusion on runtime upload validation.

Neither an authenticated Customer nor Staff write-denial matrix was completed. Do not reuse Phase 04's read-only 403s as evidence for product/price/image/category/modifier/promotion mutations. No QA catalogue records, IDs, uploaded files, basket items, promotions or orders were created, so no cleanup was necessary. No SQL writes, application source changes, tests outside browser QA or migrations. To resume, obtain a **manual development Admin sign-in in the same isolated browser used for execution** and distinct designated role contexts; create fresh QA-prefixed records through the portal only.
