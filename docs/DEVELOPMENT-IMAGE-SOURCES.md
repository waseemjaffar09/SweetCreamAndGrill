# Step 17B — development image source manifest

**Current status: partial local illustration import.** The stock photography checklist below remains outstanding. The separate `DevelopmentImages/manifest.csv` is the supplied AI-generated demo collection, not licensed stock photos or verified pictures of the dishes. The Development import queried 30 products, matched exact slugs and names, replaced 13 primary seed placeholders, checked the main and thumbnail files, and assigned a 1190×184 banner where none existed. No logo supplied. No remote downloads. Creator and external license not specified; development use only, production approval pending.

For each imported slug, intake is `DevelopmentImages/products/<slug>.webp`; output is `/api/media/<key>-product.webp` and `/api/media/<key>-product-thumb.webp`. Keys below are from the successful run, not proposed URLs.

| Imported slug | Managed key |
|---|---|
| single-smash-burger | 3d0a1b49460043d1a8fe32cf456413ae |
| double-smash-burger | 5e14c8a5ad504b6289da820ffc562d00 |
| triple-smash-burger | e3470b6c2a2f485cab481cecfe5226d9 |
| classic-chicken-burger | f752b70371da4465bc60fe58e47ae04b |
| margherita-pizza | a96048097fb14bf5a7066b6dff4e7a3b |
| chicken-tikka-pizza | c3bf4f2c955c417192a11498e8a4fcc3 |
| pepperoni-pizza | c4e8ccf5b0a94e03870fa930229b1a02 |
| loaded-chicken-fries | fd713d73569245cd89608bc41ce6250c |
| lotus-biscoff-waffle | 7c702f5e1d2d4710b8ca5f646ed96fb3 |
| oreo-milkshake | b9c6fe10dec241298fd2dd649f7b30f5 |
| kinder-bueno-milkshake | 2aa4a82232564dcbb0b379d48e29cee8 |
| strawberry-milkshake | 9fcd598ba36e459988bde536193c7e7f |
| blue-raspberry-slush | d04092183c5948b3a79dfbb5142afbe1 |

Banner: `restaurant-banner.webp` → `/api/media/37b7e05488614d58a74496bdbd990bcc-category.webp` (the storage service uses the category suffix for a main-only image). Peri Peri Chicken Burger, Strawberry Chocolate Waffle and Coca-Cola were held for review; 14 missing rows were left alone. To inspect without writing: `dotnet run --project src/SweetCreamAndGrill.API --launch-profile https -- --development-images=inspect`. For an approved isolated target only, change `inspect` to `apply` and pass `--confirm-isolated-development=true`, `--confirm-server=...`, `--confirm-database=...`. Never run the catalogue seeder to import images.

## Provenance and paths

The following fields apply to **every pending row**: original image source URL: **not selected**; creator: **unknown**; license/usage terms: **not verified**; downloaded path: **none**; optimized managed path: **none**; thumbnail path: **none**; association: **not attempted**. The filenames are proposed local intake names, not links, actual files or managed storage names. Use the actual extension matching the supplied bytes. For each acquired asset, replace its pending status with its provider asset ID, original source page, photographer/credit, license URL and retrieval date, actual intake path, product/image ID and the main/thumbnail references returned by the image service. Do not record API keys, signed download URLs or credentials.

| Product / use | Requested intake filename | Visual match required | Status |
|---|---|---|---|
| Smash Burger Meal | smash-burger-meal.jpg | Seared beef burger, fries and drink together | Pending |
| Chicken Burger Meal | chicken-burger-meal.jpg | Crispy chicken burger with fries and drink | Pending |
| Pizza Meal Deal | pizza-meal-deal.jpg | Personal pizza, side and drink | Pending |
| Single Smash Burger | single-smash-burger.jpg | Single thin griddled beef patty and pickles | Pending |
| Double Smash Burger | double-smash-burger.jpg | Two distinct thin beef patties and cheese | Pending |
| Triple Smash Burger | triple-smash-burger.jpg | Three visible beef patties | Pending |
| Classic Chicken Burger | classic-chicken-burger.jpg | Breaded chicken fillet in a bun with lettuce | Pending |
| Peri Peri Chicken Burger | peri-peri-chicken-burger.jpg | Grilled, peri-peri-glazed chicken in a bun | Pending |
| Double Chicken Burger | double-chicken-burger.jpg | Two chicken fillets, not beef patties | Pending |
| Margherita Pizza | margherita-pizza.jpg | Tomato and mozzarella; no meat toppings | Pending |
| Chicken Tikka Pizza | chicken-tikka-pizza.jpg | Pizza topped with spiced chicken and peppers | Pending |
| Pepperoni Pizza | pepperoni-pizza.jpg | Clearly visible pepperoni and mozzarella | Pending |
| Crispy Chicken Wrap | crispy-chicken-wrap.jpg | Cut wrap showing breaded chicken and salad | Pending |
| Peri Peri Chicken Wrap | peri-peri-chicken-wrap.jpg | Cut wrap with grilled spiced chicken | Pending |
| Peri Peri Wings | peri-peri-wings.jpg | Glazed chicken wings, not boneless strips | Pending |
| Crispy Chicken Strips | crispy-chicken-strips.jpg | Breaded boneless chicken strips | Pending |
| Loaded Chicken Fries | loaded-chicken-fries.jpg | Fries topped with chicken and sauce | Pending |
| Loaded Beef Fries | loaded-beef-fries.jpg | Fries topped with beef and cheese | Pending |
| Regular Fries | regular-fries.jpg | Plain salted fries, no loaded toppings | Pending |
| Mozzarella Sticks | mozzarella-sticks.jpg | Breaded cheese sticks | Pending |
| Lotus Biscoff Waffle | lotus-biscoff-waffle.jpg | Waffle with caramelised biscuit crumbs | Pending |
| Strawberry Chocolate Waffle | strawberry-chocolate-waffle.jpg | Waffle, strawberries and chocolate drizzle | Pending |
| Chocolate Chip Cookie Dough | chocolate-chip-cookie-dough.jpg | Baked dessert cookie dough, not packaged cookies | Pending |
| Chocolate Fudge Brownie | chocolate-fudge-brownie.jpg | Dense square brownie with chocolate fudge | Pending |
| Chocolate Sundae | chocolate-sundae.jpg | Layered chocolate ice cream and sauce | Pending |
| Oreo Milkshake | oreo-milkshake.jpg | Cookies-and-cream shake with chocolate sandwich cookie crumbs | Pending |
| Kinder Bueno Milkshake | kinder-bueno-milkshake.jpg | Creamy chocolate-wafer shake | Pending |
| Strawberry Milkshake | strawberry-milkshake.jpg | Pink strawberry shake | Pending |
| Blue Raspberry Slush | blue-raspberry-slush.jpg | Bright blue crushed-ice slush | Pending |
| Coca-Cola | coca-cola.jpg | Chilled cola; no competing brand or implied endorsement | Pending |
| Restaurant banner | restaurant-food-spread.jpg | Wide spread of burgers, pizza, fries, dessert and shakes; usable crop near 12:5 | Pending |
| Official restaurant logo | sweet-cream-and-grill-official-logo.png | Owner-supplied original light-pink artwork only; retain text fallback meanwhile | Owner asset required |

## Bulk acquisition and association gates

1. Use one authorised stock API or a single licensed local asset collection, not 30 manual uploads. Check suitability and commercial/demo rights per asset, including provider attribution and trademark restrictions. Stock access alone does not establish a photo matches the dish. Skip unsuitable or ambiguous results. Do not scrape Toast, remove watermarks, hotlink, or manufacture source URLs.
2. Confirm the isolated Development SQL server and database names; enumerate actual product IDs/slugs, image rows and restaurant branding. Resolve one unique match per row. Preserve non-placeholder photos (including non-primary photos) and existing approved branding. Skip conflicts. Do not rerun the catalogue seeder.
3. Use Step 10's `IImageManagementService.UploadAsync` for authorised writes. Process validated JPEG/PNG/WebP bytes; product defaults: fit within 1200×1200 and 400×400, main and thumbnail WebP; banner: fit within 1920×800. Keep aspect ratio. Use descriptive alt text for the actual photograph, **not** the seed's `Development placeholder for ...` marker. The frontend intentionally hides that marker. Managed names are assigned by storage; do not construct URLs or modify files shared by seed rows in place.
4. Record the source ID/content digest and returned references; on repeat, skip already associated assets or any administrator replacement. Use the existing managed banner operation and leave logo unchanged without official artwork. Verify main and thumbnail GETs and card/banner rendering at desktop and mobile widths before marking an entry complete.

## Original pre-bundle verification record (superseded by the local import above)

No authorised provider download facility or licensed source collection was available in this session. No downloaded photos, optimized photos, thumbnails, product associations or banner writes. No source/licensing assertions made. No approved logo found in the workspace search. Runtime SQL count, physical media-file inventory, current branding values and browser rendering were not verified. Documentation-only change; no Step 17B build or tests run.
