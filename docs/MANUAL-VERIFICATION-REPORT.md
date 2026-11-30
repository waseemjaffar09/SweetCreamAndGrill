# Step 24 — manual verification ledger

Environment: existing local API and confirmed isolated `(localdb)\MSSQLLocalDB` / `SweetCreamAndGrillDb`. No accounts provisioned, passwords changed, orders created, provider operations invoked, settings changed, or migrations applied. Prior-step observations are not current passes. A build is not a browser check.

| ID/module | Preconditions and manual procedure | Expected | Actual / evidence | Status |
|---|---|---|---|---|
| M01 readiness | Development API running; GET `/health/ready` via trusted localhost TLS | Healthy | HTTP 200, no-store/no-cache | Passed |
| M02 availability | GET `/api/v1/restaurant/availability` | Restaurant-local zone | 200, Europe/London | Passed |
| M03 catalogue | GET `/api/v1/menus` | Populated menus | 200; three menus. Item visibility/order not individually checked | Passed |
| M04 methods | GET `/api/v1/payments/methods` | Backend advertises current configuration | 200; `[1]` (cash only). No implication of Stripe readiness | Passed |
| M05 admin privacy | No credentials; request `/api/v1/admin/restaurant/settings` | Denied and non-cacheable | HTTP 401, Cache-Control: no-store | Passed |
| M06 database | Integrated-auth read-only SELECT on confirmed database | Read counts and configured zone without exposing customer data | 30 products, 30 product image rows, Europe/London. Rows do not imply approved photographs | Passed |
| M07 storage | Check configured local application-data media directory | Directory exists outside application deployment | `%LOCALAPPDATA%\SweetCreamAndGrill\images` exists; per-reference file integrity not checked | Passed |
| M08 public UX | Browser; open menu, navigate categories, featured/sold-out cards, search, images, header/footer | Database-backed content; fallback and closure distinct | No browser observation | Blocked |
| M09 customization | Browser + representative seeded products; compare simple, variant, required, optional, multiple, priced and unavailable selections; edit quantities/instructions | Valid preview agrees with server, invalid picks cannot place | Source reviewed; no basket written | Not Executed |
| M10 cart/discounts | Guest then designated customer; create, edit, remove, clear, apply/remove coupon, restore, merge, accept price changes; second session edits cart | One owner-scoped basket; stale writes conflict; authoritative totals | No session or writes | Not Executed |
| M11 fulfillment | Basket; review collection, valid/invalid/outside postcode, minimum/free threshold, switch methods | Unknown fee not zero; collection no fee | No quotes submitted | Not Executed |
| M12 opening/scheduling | Isolated schedule with overnight, DST, closed/special dates; review ASAP and future selection, compare checkout in a different browser zone | Backend decides eligibility; quote times labelled in restaurant zone | Zone read only; no schedule or browser exercise | Not Executed |
| M13 checkout | Confirmed guest and registered baskets; inspect empty, changed, expired and accepted quotes; recover original submission | No invalid placement; replay returns same order | No placement | Not Executed |
| M14 cash/order lifecycle | Designated operator + two isolated collection/delivery orders; accept, prepare, ready or dispatch, confirm receipt, complete; separately reject/cancel | Valid transitions only, original receipt preserved, no duplicate cash revenue | No designated session/orders | Blocked |
| M15 Stripe | Card enabled in isolated sandbox, official test methods and signed forwarding; success/decline/3DS, interrupt/resume, reconcile and review refund limits | Only verified provider evidence finalizes; idempotent and recoverable | Card not advertised; no sandbox credential/forwarding sign-off | Blocked |
| M16 live tracking | Owner and operator browsers; observe committed status, notification, duplicate handling, reconnect/REST refresh and unsubscribe | Authorized state converges with receipt; private data scoped | No connected sessions | Blocked |
| M17 identity | Designated staff/customer/admin; sign in, refresh, sign out, verify role menu and server access. Designated disposable account only for password-change and restart checks | Current password required, old sessions revoked, provisioning does not reset password | Anonymous denial only (M05); no credential changes | Blocked |
| M18 admin catalogue | Authorized admin; create demo structure/product, price, image, variant, modifiers/allergens, ordering and promotion; archive demo | Editable, reflected in public fresh GET; history unchanged | Current route map uses placeholders | Blocked |
| M19 restaurant/settings | Dedicated admin plus reversible settings baseline; update/restore profile, branding, weekly/special hours, pause, zones, minimums and methods | New reads use persisted settings; old orders unaffected | No changes made or needing restoration | Blocked |
| M20 media lifecycle | Approved files and isolated record; upload, replace, primary selection, remove, verify prior reference retained on failure | Managed files, thumbnails, safe cleanup | Directory only (M07) | Not Executed |
| M21 layout/accessibility | Review menu, dialog, cart, checkout, tracking, admin drawer/tables/forms at 320/375/430/768/1024/1280/1440/1920 px; keyboard/focus, feedback, reduced motion | No viewport overflow; usable without pointer/audio | No viewport measurements or screenshots; no WCAG certification | Blocked |
| M22 scheduled live board | Operator, mixed historical/active scheduled orders; select Scheduled in Live orders, then history | Live lists actionable orders, history remains searchable | Routing correction source-reviewed, not exercised | Blocked |
| M23 authenticated cache | Operator GETs across admin routes through target proxy | Authenticated responses also non-cacheable | Only anonymous denial observed | Not Executed |

Initial local HTTP client did not trust the development certificate. A single retry trusted the public development certificate explicitly and retained normal TLS/hostname validation. No proxy or application TLS setting was weakened.
