# Step 16A — isolated development catalogue

This fixture is for local frontend work through the existing APIs. It does not configure a real business. Do not run it against a shared or operational database. It does not run on API startup. No schema migration, admin password, payment, order history, Angular fixture or external photograph is included.

## Run from the solution root in Developer PowerShell

```powershell
dotnet build sweetcreamandgrill.slnx
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --no-build --project src/SweetCreamAndGrill.API --launch-profile https -- --development-seed=inspect
```

Compare the printed server and database names with the **owner-confirmed isolated development target**, not merely the environment name. Never paste connection strings. If migrations are pending, stop. Review them separately; this command never applies them. After confirming the target:

```powershell
$server = Read-Host 'Confirmed isolated SQL Server instance'
$db = Read-Host 'Confirmed isolated development database name'
dotnet run --no-build --project src/SweetCreamAndGrill.API --launch-profile https -- --development-seed=apply --DevelopmentSeed:Enabled=true --confirm-isolated-development=true "--confirm-server=$server" "--confirm-database=$db"
```

Repeat the same apply command to verify the skip report. DevelopmentSeed defaults: Enabled=false, IncludeImages=true, OfferDays=90 (1–365). Required catalogue groups are applied together rather than permitting invalid partial catalogues. Do not permanently enable writes in source control.

## Ownership and cleanup

SQL Server serializable transaction, transaction-owned application lock, initially empty seed tables (existing allergen list excepted) and a versioned database-level extended property. Snapshot hashes include ids and persisted values, including rowversions where mapped. The receipt is written in the same transaction. The database user needs metadata visibility and permission to add/drop this database-level property. Receipts and SQL rows must be backed up together. A lost receipt, unrelated restaurant or occupied seed table is not automatically adopted. Reapplying skips the entire receipt; it does not repair individually edited/deleted rows. Role provisioning reuses Identity and never creates an account in this command.

Optional removal: stop the API, back up database and managed files, then use the **same command and confirmations** with `--development-seed=remove`. Unchanged ownership snapshots are required for every seed table; dependent data or changed rows block the whole operation. Only captured ids are targeted. Shared roles and prior allergen reference data remain. Removal intentionally leaves immutable media files for offline unreferenced-file reconciliation; do not recursively delete the media root. Interrupted/ambiguous commits likewise require reconciliation against SQL references. Never drop the receipt to bypass checks.

## Expected fixture (not verified insert counts)

Sweet Cream & Grill / sweet-cream-and-grill; Freshly prepared burgers, pizzas, desserts and milkshakes. Address line explicitly says development placeholder; Demo Town, RM6 1AA, GB. No phone, email, logo or banner. GBP, Europe/London; delivery, collection, guest and scheduled ordering enabled. Cash only, £10 minimum, 20-minute preparation, seven-day horizon. Acceptance enabled subject to normal hours: noon to 23:00 except Friday and Saturday noon to 02:00 the following day.

| Menu | Category | Products and demo GBP base prices |
|---|---|---|
| Hot Food | Meal Deals | Smash Burger Meal 10.99; Chicken Burger Meal 7.99; Pizza Meal Deal 12.99 |
| | Smash Burgers | Single Smash Burger 5.99; Double Smash Burger 7.99; Triple Smash Burger 9.99 |
| | Chicken Burgers | Classic Chicken Burger 4.99; Peri Peri Chicken Burger 5.99; Double Chicken Burger 6.99 |
| | Pizzas | Margherita Pizza 6.99; Chicken Tikka Pizza 7.99; Pepperoni Pizza 7.99 |
| | Wraps | Crispy Chicken Wrap 5.49; Peri Peri Chicken Wrap 5.99 |
| | Wings & Strips | Peri Peri Wings 4.99; Crispy Chicken Strips 4.49 |
| | Loaded Fries | Loaded Chicken Fries 6.99; Loaded Beef Fries 7.49 |
| | Sides & Dips | Regular Fries 2.49; Mozzarella Sticks 3.99 |
| Sweet Food | Waffles | Lotus Biscoff Waffle 8.99; Strawberry Chocolate Waffle 8.99 |
| | Cookie Dough | Chocolate Chip Cookie Dough 7.99 |
| | Brownies | Chocolate Fudge Brownie 5.99 |
| | Ice Cream & Sundaes | Chocolate Sundae 4.99 |
| Drinks | Milkshakes | Oreo Milkshake 4.99; Kinder Bueno Milkshake 4.99; Strawberry Milkshake 4.49 |
| | Slushes | Blue Raspberry Slush 2.99 |
| | Soft Drinks | Coca-Cola 1.49 |

Pizzas: 9/12/15-inch with full prices base/+3/+6. Shakes: Regular/Large/Extra Large base/+1/+2. Wings: 5/8/12 for 4.99/6.99/9.99. Strips: 3/5/8 for 4.49/6.49/9.49. First size is default. Triple Smash Burger and Chocolate Fudge Brownie remain visible but unavailable. Featured: Double Smash Burger, Classic Chicken Burger, Chicken Tikka Pizza, Loaded Chicken Fries, Lotus Biscoff Waffle, Oreo Milkshake.

Modifiers: Burger Extras 0–4 (single smash override 2); Choose Your Sauce 0–2; Make It a Meal 0–1; Pizza Crust 1; Pizza Toppings 0–5; Dessert Toppings 0–4 (Chocolate Pieces unavailable); Choose Ice Cream 1; Milkshake Extras 0–3; Choose Your Drink 1; Choose Spice Level 1. First option defaults in required groups. Group options, decimal surcharges and assignment patterns are in `DemoCatalogue.Groups` and `DemoCatalogue.Add`. Fourteen allergen reference categories only when the master list is empty; **no product-level claims**, including allergen-free claims.

| Zone | Districts | Fee / minimum / free threshold | Minutes |
|---|---|---|---|
| Local | RM6, RM7 | 1.99 / 10 / 25 | 25 |
| Extended | RM8, RM9 | 2.99 / 15 / 35 | 35 |
| Outer | RM10, RM11 | 3.99 / 20 / 45 | 45 |

DEMO10: 10% off £15; DEMO5: £5 off £25. Each coupon limited to 100. Public, not automatic, no changes to stacking or checkout logic.

**Image manifest:** every product listed above → one primary reference to a locally generated neutral plate illustration, with product-specific placeholder alt text. A single immutable main WebP and thumbnail are shared. No external URL, image download, logo or banner. All 30 licensed product photographs and any owner-approved official branding are still needed. Replace all demonstration prices, recipe/allergen data, address, hours, fulfilment coverage and promotions before release. See README’s existing `--provision-identity=true` and User Secrets bootstrap instructions if an administrator is needed. Never commit credentials.

## Verification record

Read-only preflight reached SQL Server in Development and returned zero pending EF migrations. The debugger session did not yield confirmed target names. No write operation, second-run verification, removal or post-seed API verification has been established. A startup-project compilation is not a recorded complete solution build. After authorised apply, compare logged per-table counts on both runs; in Swagger read restaurant, hours, availability, menus/categories, featured products, detail, modifiers, search and offers, and check a sample postcode via the public delivery checker. Do not place an order. No automated tests or migrations were executed.
