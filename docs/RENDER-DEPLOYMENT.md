# Step 25A — Render deployment runbook (preparation only)

**Topology:** one paid Linux Docker Web Service, one instance, one persistent disk, and separately hosted Microsoft SQL Server. The .NET 10 API references Infrastructure/Application/Domain. Angular 22.3 uses `@angular/build:application` with `src/main.ts`, no SSR entry point, hydration target or Node server. The root Dockerfile runs `npm ci` and the existing production configuration, then packages `dist/SweetCreamAndGrill.Client/browser` in ASP.NET Core `wwwroot`. Node is build-time only. `/api/v1`, `/api/media` and `/hubs/orders` stay on the browser origin. Do not configure a second static site or a catch-all Render rewrite. `proxy.conf.json` is only for local `ng serve`.

For the opt-in Windows SQLEXPRESS deployment over a private tailnet, follow [Step 25B](RENDER-LOCAL-SQLSERVER.md) for the network, runtime secret and certificate settings instead. The direct SQL path remains the default.

## Dashboard settings (when a reviewed staging release is approved)

| Render field | Value |
|---|---|
| New service | **Web Service**, Git repository `waseemjaffar09/SweetCreamAndGrill`, branch `main` after review |
| Name | `sweetcreamandgrill` if available; use the **actual** assigned hostname below |
| Language / runtime | Docker; Linux amd64 |
| Region | Same/nearest available region to the approved SQL Server; use that region's outbound addresses for DB firewall rules |
| Root directory | Leave blank (repository root) |
| Dockerfile path / build context | `./Dockerfile` / `.` |
| Build command, Docker command override, pre-deploy command | Leave blank. By default the entrypoint executes `dotnet SweetCreamAndGrill.API.dll` directly; tunnel startup is opt-in. |
| Auto-deploy | Off/manual pending release review |
| Instances / disk | One paid disk-capable instance, autoscaling off; mount persistent disk at `/var/data`. Size for originals, thumbnails, key retention and growth |
| Health check path | `/health/ready`; `/health/live` is process-only. Readiness uses EF `CanConnectAsync`, not a migration or schema check |
| Port | `PORT=10000` (default in image); Kestrel binds `0.0.0.0:$PORT`. Public TLS terminates at Render |

### Environment (Dashboard → Environment; no secrets at build time)

| Key | Runtime value / requirement |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production`; do not set `DOTNET_ENVIRONMENT` to a conflicting value |
| `Application__PublicUrl` | Exact public HTTPS origin, e.g. `https://sweetcreamandgrill.onrender.com` **only if assigned**. No path, query, user info or fragment. Angular uses relative API/hub URLs; if no explicit trusted origins exist, this supplies the trusted browser origin |
| `AllowedHosts` | Exact served hostname(s), without scheme/port, separated by semicolons. Include the service hostname used for health checks and approved custom domain if applicable |
| `Authentication__TrustedOrigins__0` | Optional for one origin with `Application__PublicUrl`. To support multiple approved origins, set the **full list**, including the canonical one, using `__0`, `__1`, etc.; no trailing slash. `Cors__AllowedOrigins__0` is unnecessary for same-origin traffic; do not use `*` |
| `ReverseProxy__KnownNetworks__0` | **Operator input required:** verified immediate Render ingress proxy IP as `/32` (IPv6 `/128`) or verified dedicated ingress CIDR, additional entries numbered consecutively. Obtain the actual trusted peer/range for the service; do not substitute Render's outbound DB allowlist or trust an entire private network shared with other workloads |
| `ConnectionStrings__DefaultConnection` | **Secret:** managed SQL Server/Azure SQL connection details from the database administrator, encrypted transport, validated server certificate and least-privileged SQL identity. Never include a real connection string in Git, Docker build args, command history or logs |
| `Jwt__SigningKey` | **Secret:** Base64 of at least 32 cryptographically random bytes; stable across restarts. Coordinate rotation with session impact |
| `Jwt__Issuer`, `Jwt__Audience` | Set consistently, e.g. existing defaults `SweetCreamAndGrill` and `SweetCreamAndGrill.API` |
| `ImageStorage__StorageProvider`, `ImageStorage__RootPath`, `ImageStorage__PublicBaseUrl` | `Local`, `/var/data/images`, `/api/media` respectively. The path default in the Docker image is absolute |
| `DataProtection__KeyPath` | `/var/data/keys` (image default). Never put this path under `wwwroot` or the managed image directory |
| `Stripe__Enabled` | `false` by default. Existing provider is **sandbox only**. If separately approved for staging, use `true` with `Stripe__SecretKey`, `Stripe__PublishableKey`, `Stripe__WebhookSecret` from the same test environment. Webhook: `/api/v1/payments/webhooks/stripe`. Do not supply live keys |
| `BootstrapAdmin__Enabled` | `false`; no bootstrap credentials in the Web Service |
| `Restaurant__Id` | Supply the approved restaurant identifier if the database has more than one location |

**Proxy gate:** trust one immediate hop for `X-Forwarded-Proto` and `X-Forwarded-For` before HTTPS checks. Only loopback is trusted by default. Verify Render sanitizes/appends the forwarded values authoritatively and that no untrusted service can impersonate the configured peer. If the ingress boundary cannot be verified, stop: do not clear trusted proxy lists, use `/0`, turn on global forwarded headers, force every request to HTTPS in code, or disable cookie/CSRF checks. Keep Render's edge HTTPS redirect enabled. Verify external HTTPS, `Secure` host-prefixed cookies, normal sign-in/refresh, origin rejection and absence of redirect loops on staging. No forwarded host override is needed.

**Realtime:** preserve upgrades as well as HTTP negotiation/long polling on `/hubs/orders`. The existing Angular client explicitly uses long polling; the server's WebSocket support is retained. A successful negotiate response alone is not a WebSocket test. Do not allow bearer tokens in query strings or enable sensitive request logging. No backplane is configured: stay single-instance.

## Storage and operations

- Use a real persistent mount, not the container writable layer. Before traffic, verify the mounted path is writable by the non-root .NET `app` user (check `id` in the image); prepare ownership/permissions on the actual volume if necessary. Keep `keys` private to the service account (0700), media and keys in separate directories. Do not solve permission errors with world-writable permissions or a root web process. Mounting a disk can hide image-layer ownership.
- Back up and restore SQL data, its corresponding managed WebP files/thumbnails and the **entire** Data Protection ring together. Use encrypted storage and tightly controlled backups. File-system key persistence alone does not encrypt key XML at application level; if policy requires wrapping keys with a certificate/KMS, that integration is a separate release gate. Never delete old keys on redeploy. Changing the application discriminator invalidates existing protected payloads.
- Only `Local` image storage is implemented. No bucket name or S3-style env var enables object storage. That requires an approved implementation preserving the existing image service contract and lifecycle. Do not import development photos automatically. Smoke-test image upload/read and key continuity across a staging redeploy with approved disposable data.
- Persistent disks restrict scaling and may introduce downtime during deploys. Plan a maintenance window, monitor storage and take independent backups. Do not store SQL Server database files on the web-service disk.

## Database and migrations (explicit DBA operation)

Use reachable SQL Server or Azure SQL, not PostgreSQL, SQLite, Windows LocalDB, attach-file databases or an embedded DB. Allow only the required network path, use TLS and a dedicated runtime identity without schema-administration privileges. Separate migration credentials from runtime credentials.

1. Select the intended database from a trusted administration workstation. Confirm server, database, schema, current `dbo.__EFMigrationsHistory` and verified backup/restore point. Resolve any prior empty/incomplete or baseline migrations against the actual schema before applying changes.
2. From the reviewed repository root with .NET 10, set `ASPNETCORE_ENVIRONMENT=Production` and inject `ConnectionStrings__DefaultConnection` privately for the design-time factory. Restore the pinned tool: `dotnet tool restore --tool-manifest ./dotnet-tools.json`.
3. Generate, **do not execute automatically**, a reviewable script from the repository root: `dotnet tool run dotnet-ef migrations script --idempotent --project src/SweetCreamAndGrill.Infrastructure --startup-project src/SweetCreamAndGrill.API --configuration Release --output migration-review.sql`. Confirm `dotnet tool list --local` identifies this repository's manifest, not another installation.
4. Review operations and rollback impact, rehearse on a restored non-production copy, then have the DBA apply only the approved script to the verified target during maintenance. Verify migration history, schema and runtime permissions. No startup migration, Render pre-deploy migration, seeding or schema reset is configured.

## First administrator — production release gate

The existing first-Admin provisioner is explicitly **Development only**; it checks the exact server/database, uses Identity validation and a transaction, and refuses to elevate an existing non-Admin. Even a preexisting Admin token is rejected outside Development by `AuthenticationConfiguration`. Serving `/admin` returns the Angular shell, **not operator authorization**. For an isolated local development DB only, follow the target-confirmed procedure in the README and remove bootstrap secrets immediately afterward. Do not run that procedure against hosted SQL, flip Render to Development, edit role rows, or use local recovery on Render. A reviewed production privileged-account enrollment and authentication policy is required **before going live**. No administrator account is created by the image.

## Staging verification, promotion and rollback

1. Start Docker's Linux engine; from repository root run `docker build --platform linux/amd64 -t sweetcreamandgrill:25a .`. Test the image as its non-root user with a private environment file outside the repository, a dedicated writable volume and a disposable staging SQL Server. Do not pass real secrets as build args. Verify `/health/live` and `/health/ready` separately. A database outage must not return a healthy readiness check.
2. Verify GET/HEAD deep links (`/admin`, `/menu`, `/cart`, `/checkout`, `/orders/<designated-QA-id>`), hashed JS/CSS/fonts, and a missing API path (not HTML). Verify unauthorized admin API calls remain denied. Exercise HTTPS proxy behavior, media/keys, payment sandbox if enabled, and authorized realtime transports. A successful SPA shell response is not a business-workflow pass.
3. Only after these checks and existing production-readiness gates pass, manually deploy a reviewed commit. Preserve the previous release ID, environment inventory, DB backup, media and key backups. No deployment or push is part of 25A.
4. If the schema is backward-compatible, roll back to the prior known-good Render deploy and verify health/session/media behavior. Code rollback does **not** roll back SQL, disk files or environment secrets. For incompatible schema/data changes stop writes and use the rehearsed, DBA-approved recovery plan; do not blindly run down migrations or restore an old disk over newer orders.
