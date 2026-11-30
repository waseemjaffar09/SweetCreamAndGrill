# Temporary Render demo images

Flat directory: approved managed WebPs only. This README is excluded from Docker. Do not copy the development intake collection, user profile, whole storage root, keys or databases. A managed filename does not establish approval for public use.

1. On the machine with the managed files, verify the effective local `ImageStorage:RootPath` (default `%LOCALAPPDATA%\SweetCreamAndGrill\images`). On the intended SQL database, review the following read-only inventory. Match the current public menu and restaurant branding; exclude unpublished, obsolete, private or unlicensed media. Review blank/placeholder, absolute, localhost, incorrectly cased or Windows paths separately; do not silently rewrite records or rename files. The suffix may be `-category.webp` even for branding. Do not infer the role from the suffix.

```sql
SELECT 'restaurant logo' AS usage, LogoUrl AS reference FROM restaurant.Restaurants
UNION ALL SELECT 'restaurant banner', BannerImageUrl FROM restaurant.Restaurants
UNION ALL SELECT 'category', ImageUrl FROM menu.Categories
UNION ALL SELECT 'product', ImageUrl FROM menu.ProductImages;
```

2. Save **only** the approved `/api/media/<filename>` values, one per line without headers, to a text file outside Git. Product thumbnails are derived from the product filename. From the repository root in PowerShell, run `./scripts/Stage-DemoImages.ps1 -ApprovedReferences $list -WhatIf` with `$list` set to the file path. Inspect the reported counts/missing names, then rerun without `-WhatIf`. Use `-Root` for an explicitly verified storage override. The script does not change the database or source files. Review all staged WebPs before committing them, including thumbnails. The directory must contain no subfolders.

3. Build from the repository root: `docker build --platform linux/amd64 -t sweetcreamandgrill:demo .`. An empty asset set is not a deployable demo. Check file permissions without network access or secrets: `docker run --rm --network none --entrypoint sh sweetcreamandgrill:demo -ec 'test -r /var/data/images && ls /var/data/images/*.webp >/dev/null && touch /var/data/images/.write-check && rm /var/data/images/.write-check'`.

4. Before deployment confirm no Render disk mounted on `/var/data` or `/var/data/images` will hide the packaged files. If one exists, stop and arrange a separately approved, non-overwriting copy of the reviewed files into that volume; do not detach or clear it (it may also hold Data Protection keys). Keep the existing tunnel, API entrypoint, and image root unchanged. On an ephemeral filesystem **new uploads may disappear on restart, replacement or redeploy** even though database references survive. The image contains only the reviewed snapshot. Back up demo uploads independently if needed.

5. After deploying the reviewed commit, use Playwright on `/menu`: scroll lazy images into view, verify the intended logo/banner/product photos (not placeholders) decode with positive natural width, and check actual requests for 200 `image/webp` from the same origin. Check CSS background images separately by fetching/decoding their computed URLs. Request every approved `/api/media/<filename>` including thumbnails and category images with exact case. No media request should target localhost. Verify an upload with an authorized operator and a disposable demo item only; refresh the public page and check the new media URL decodes. Do not replace approved originals for this test.
