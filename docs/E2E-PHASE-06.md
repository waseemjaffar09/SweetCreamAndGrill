# Step 24O.6 — restaurant operations preflight

**Result: Blocked before application access.** No `SweetCreamAndGrill.API` process was found by name. Both `127.0.0.1:4200` and `[::1]:4200` refused a TCP connection. The workspace's registered isolated Playwright MCP customer preflight returned `No usable browser evidence: Browser prerequisite check unavailable`. This does not establish a routing, login, database or application defect.

For **each case below**, status is **Blocked**, actual result is **workflow not reached**, and the shared prerequisite is the existing local frontend and Debug API bound to the confirmed isolated SQL database. No defect ID, confirmed product root cause, modified application file, retest or screenshot applies. No settings snapshot was collected against an unconfirmed target. No writes, test orders, QA baskets, image changes or records were made. Restoration was unnecessary; a final database comparison was not performed. No builds or unit tests ran.

| TC | Additional precondition → expected evidence |
|---|---|
| 086 | Authorized Admin → settings sections, loading, controls and saved values |
| 087 | Profile snapshot → validated profile edit persists and appears publicly |
| 088 | Contact/address snapshot → valid edit appears in menu/footer/collection |
| 089 | Approved logo and reversible storage → upload, verify, restore original |
| 090 | Approved banner and reversible storage → replace, verify cache/layout, restore |
| 091 | Ordering snapshot → saved preferences enforced and restored |
| 092 | Accepting orders → pause confirmed, backend rejects ineligible new orders |
| 093 | Paused service → resume respects hours; original state restored |
| 094 | Collection basket → disabling/re-enabling collection enforced |
| 095 | Delivery basket → disabling/re-enabling delivery enforced |
| 096 | Separate guest → guest checkout policy controls access; basket retained |
| 097 | Week/time zone snapshot → weekday edit persists and public hours agree |
| 098 | QA weekday → split periods persist; overlap rejected |
| 099 | QA overnight period → local midnight and end boundaries verified |
| 100 | QA source/targets → copy persists on save, discard leaves schedule intact |
| 101 | Unused QA date → special hours override week, record safely removed |
| 102 | Actual scheduling horizon/zone → valid and invalid slots evaluated |
| 103 | Unused coverage → uniquely named QA zone persists with correct summary |
| 104 | QA zone → edit persists under same ID without duplicate |
| 105 | Known coverage → admin/public normalization and results agree |
| 106 | QA coverage fixtures → duplicates/overlaps follow documented precedence |
| 107 | QA zone and basket → fee changes propagate to authoritative quotation |
| 108 | Qualifying basket subtotals → below/exact/above minimum enforced |
| 109 | Configured threshold → delivery fee recalculates at boundaries |
| 110 | QA zone → deactivation removes coverage without changing historical orders |
| 111 | Payment preferences → eligible checkout options; no provider readiness inferred |
| 112 | Persisted footer if supported → preview, validation, save, visibility, restore |
| 113 | Authorized reversible changes → persistence across refresh and independent session |
| 114 | Designated role sessions → backend policy outcomes for each operation |
| 115 | Rendered admin/customer surfaces → six viewports and visual checks |

Combined admin-to-customer workflow: **Not Executed**. Prior phases observed auth throttling, unresolved scheduled-basket/checkout behavior and two active development catalogue QA records. These are dependencies to recheck, not Phase 06 results. Do not reuse earlier login, SQL, screenshot or quote evidence. On resume, capture field-allowlisted originals (including complete weekly/special periods, zone coverage/charges and branding references), verify restoration feasibility before writes and compare persisted values after cleanup. Keep unrelated Phase 05 fixtures untouched.
