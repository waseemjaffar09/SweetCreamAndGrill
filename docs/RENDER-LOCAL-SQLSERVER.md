# Step 25B — Render to Windows SQL Express over Tailscale

Preparation only. Use this alternative to the managed-database network path in [the Render runbook](RENDER-DEPLOYMENT.md); retain its single-instance, persistent disk, origin, proxy trust, JWT, media, backup and release gates. The Windows PC, its power/network and Internet uplink are now availability dependencies. Disable sleep while serving; plan monitored backups and recovery. No database or Render changes are performed by this repository step.

## Network and startup

Browser → Render HTTPS → Kestrel `0.0.0.0:$PORT`. Independently, SqlClient → `127.0.0.1:14330` (raw TCP) → `127.0.0.1:1055` (SOCKS5 CONNECT) → encrypted tailnet → `100.106.45.29:1433` (SQLEXPRESS). SQL TLS is end-to-end to the Windows instance; neither local listener terminates it. No router port forwarding, public SQL endpoint, UDP SQL Browser discovery, `/dev/net/tun`, NET_ADMIN, privileged container or second Render service.

The root Dockerfile copies the CLI and daemon from `tailscale/tailscale:v1.104.7` and publishes the .NET 10 forwarder. Its production entrypoint is `/usr/local/bin/docker-entrypoint.sh`. The tunnel is mandatory: unset selects the tunnel, false fails startup. Visual Studio API startup outside the image is unchanged; leave the flag unset there.

The entrypoint validates inputs, creates a private temporary directory, starts userspace `tailscaled` with memory-only state, and runs a bounded `tailscale up` with a private temporary key file. After removing the file it polls local daemon status with deadlines: backend `Running`, self online, self hostname `sweetcream-render` and a self tailnet IPv4 address. It then probes the loopback SQL listener for up to 20 seconds. A local accept is **not** enough: only a successful SOCKS CONNECT response to the required SQL host sets the startup marker. The probe sends no SQL, credentials or application payload. Only then does the API start. A TCP success does not establish a successful SQL login or valid certificate.

If the node is absent, first compare the active Render deploy SHA with the reviewed commit (not just the branch name). Confirm root context, `./Dockerfile`, no Docker Command override, and the first `[sql-tunnel] Render entrypoint` line in that deploy's logs. Inspect the last completed stage before investigating SQL. Do not print the environment, auth key, status JSON or connection string.

Each SQL connection gets its own upstream connection with a five-second SOCKS negotiation deadline; up to 128 are serviced concurrently. Streams are copied in both directions, with a bounded 30-second drain after a half-close, without replay or an idle timeout on healthy pooled connections. The daemon manages transient peer/relay reconnection. Dropped SQL sessions are not resumed; subsequent connections open fresh tunnels. A child process exit brings down the service rather than leaving a broken tunnel behind. On TERM, the API gets a bounded graceful-stop interval before the tunnel is removed. No persistent Tailscale state goes on the Render disk.

## Tailnet and Windows network policy

1. Install Tailscale on Windows, connect the machine to the intended tailnet, enable unattended operation, and verify `tailscale ip -4` is `100.106.45.29`. Keep incoming tailnet connections enabled on this PC. Do not enable exit-node or subnet routing.
2. In the Tailscale admin console → **Access controls**, restrict ownership of `tag:render` to your deployment administrators. Merge a grant such as `{"src":["tag:render"],"dst":["100.106.45.29"],"ip":["tcp:1433"]}` into `grants`. Grants/ACLs are additive: remove or narrow overlapping broad allows, including a default allow-all, before claiming isolation. Verify the policy allows this port and denies other ports and destinations from the tag. Do not replace the entire tailnet policy with this fragment.
3. **Settings → Keys → Generate auth key**: select **Reusable** (a fresh node registers on every container start), **Ephemeral**, `tag:render` only, shortest practical expiry, and pre-approval if device approval is enforced. Restrict key access to operators. The entrypoint does not advertise other tags. The hostname is a label, not a firewall identity. A restart can change the node IP and can temporarily result in a suffixed name.
4. On Windows, SQL Server Configuration Manager → **SQL Server Network Configuration → Protocols for SQLEXPRESS → TCP/IP**: confirm Enabled and the already-tested fixed TCP port `1433` (not a dynamic port). For **Listen All = Yes**, inspect **IP Addresses → IPAll**; for **No**, inspect the enabled entry for the Tailscale address. Restart the instance only during an approved window if settings changed. Do not open UDP 1434 or change server-wide authentication to fix a network failure.
5. In elevated PowerShell, identify the interface with `$ts = Get-NetIPAddress -AddressFamily IPv4 -IPAddress 100.106.45.29`. Add an interface- and address-scoped inbound rule: `New-NetFirewallRule -DisplayName 'SQLEXPRESS from tailnet' -Direction Inbound -Action Allow -Protocol TCP -LocalPort 1433 -LocalAddress 100.106.45.29 -InterfaceAlias $ts.InterfaceAlias -RemoteAddress 100.64.0.0/10 -Profile Any`. The remote range accommodates ephemeral node IPs; the tailnet grant enforces the narrower source identity. Audit existing inbound SQL/program rules in `wf.msc`: remove or narrow broader allows with the administrator, retain default inbound blocking, and verify no LAN/WAN NAT or public 1433 rule. Render outbound public address allowlisting is **not** used for this path.

## SQL Server certificate and Render trust

Step 25C uses exact server certificate matching, not process-wide CA trust. Microsoft.Data.SqlClient **6.1.7** supports `Encrypt=Strict` (TDS 8.0) and `ServerCertificate` (public leaf pin). SQL Server Express 2025 supports TDS 8.0. The expected leaf must match the one actually presented; the loopback proxy is not the TLS identity. Never use `TrustServerCertificate=True` or export the server private key.

1. Use the actual Windows host FQDN for the certificate CN and DNS SAN. In `certlm.msc` → **Local Computer → Personal**, enroll or install a valid SQL Server certificate with its private key: RSA 2048 bits or stronger, legacy RSA SChannel provider, `KeySpec=AT_KEYEXCHANGE`, Key Encipherment and Digital Signature, Server Authentication EKU `1.3.6.1.5.5.7.3.1`. Check host clocks and expiry.
2. In Local Computer certificate stores install the issuing intermediates under **Intermediate Certification Authorities** and the authorized root under **Trusted Root Certification Authorities**. In Personal, right-click the SQL leaf → **All Tasks → Manage Private Keys** → grant **Read** to the actual SQL Server (SQLEXPRESS) service identity shown in Configuration Manager (often `NT SERVICE\MSSQL$SQLEXPRESS`). Do not grant the SQL application login access to the key.
3. Open SQL Server Configuration Manager as administrator → **SQL Server Network Configuration → Protocols for SQLEXPRESS → Properties → Certificate**; select that certificate. Under **Flags**, set **Force Encryption = Yes** after confirming other clients trust the certificate. Apply, then restart **SQL Server (SQLEXPRESS)** during maintenance. Inspect the SQL Server error log for the loaded certificate thumbprint and compare with the selected leaf. Stop if SQL cannot load the private key or uses a generated certificate.
4. Export the **bound leaf certificate only**: `certlm.msc` → Local Computer → Personal → Certificates → selected SQL Server certificate → **All Tasks → Export → No, do not export the private key → Base-64 encoded X.509 (.CER)**. Verify its fingerprint with the DBA through a trusted channel. Do not upload a root, chain, PFX or private key.
5. On the correct Render Docker Web Service → **Environment → Secret Files → Add Secret File**, name it `sqlserver.pem` and paste just that public PEM. The entrypoint checks `/etc/secrets/sqlserver.pem` as the same non-root UID that runs the API. In a staging service shell, `test -s /etc/secrets/sqlserver.pem && test -r /etc/secrets/sqlserver.pem && echo readable` verifies access without displaying contents. Do not change global CA trust. Coordinate SQL leaf renewal and Render file replacement in a maintenance window: a different leaf will fail readiness until the pin matches, even with the same CA or DNS name.

## Render settings and verification

On the Docker **Web Service → Environment → Environment Variables** add/edit these runtime settings. No Docker build args, command override or pre-deploy command. Store secrets only in Render, never in Git, an image, logs, screenshots or shell history.

| Key | Value |
|---|---|
| `SQL_TUNNEL_ENABLED` | `true` |
| `TS_AUTHKEY` | Secret: tagged, ephemeral, reusable auth key |
| `TS_HOSTNAME` | `sweetcream-render` |
| `SQL_TAILSCALE_HOST` | `100.106.45.29` |
| `SQL_TAILSCALE_PORT` | `1433` |
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `PORT` | `10000`; only public HTTP listener |
| `ConnectionStrings__DefaultConnection` | Secret: template below, with the correctly connection-string-escaped SQL password |
| `Jwt__SigningKey` | Secret: stable Base64 encoding of at least 32 cryptographically random bytes |
| `Jwt__Issuer`, `Jwt__Audience` | Keep `SweetCreamAndGrill` and `SweetCreamAndGrill.API` unless intentionally overridden; required values already supplied in appsettings |
| `Application__PublicUrl`, `AllowedHosts` | Exact public HTTPS origin and served hostname(s), respectively |
| `ReverseProxy__KnownNetworks__0` | Verified Render ingress peer/CIDR; not the SQL host or outbound allowlist |
| `Authentication__TrustedOrigins__0` | Optional for same-origin with PublicUrl; explicitly enumerate all approved origins if multiple are used |
| `BootstrapAdmin__Enabled` | `false`; production Admin access is a separate release gate |

`Server=tcp:127.0.0.1,14330;Database=SweetCreamAndGrillDb;User ID=sweetcream_app;Password="<Render-only password>";Encrypt=Strict;TrustServerCertificate=False;ServerCertificate=/etc/secrets/sqlserver.pem;Connect Timeout=10;`

Double a literal double quote inside a double-quoted SQL password value. Do not surround the whole dashboard value with quotes. `SQLEXPRESS` is selected by its fixed port. Use the existing read/write login only, no `db_owner`, `sysadmin` or DDL permissions. Tunnel mode rejects a different data source, failover partner, non-strict encryption, validation bypass or different pin path. Normal API startup does not migrate, seed, reset or provision identities; leave bootstrap disabled. Do not run maintenance commands in the entrypoint.

**Before deployment:** with a working Linux Docker engine, build `docker build --platform linux/amd64 -t sweetcreamandgrill:25c .`. Verify in staging with runtime secrets, the public leaf file and a non-production SQL target. Confirm non-root startup without added capabilities or a TUN device. Neither local proxy port should be externally reachable. For a negative staging TLS check mount a different valid public leaf: readiness must fail even though the TCP probe passes. Restore the correct pin and verify readiness recovers. Never weaken validation.

**When approved:** use **Save and deploy** (or **Save only**, then **Manual Deploy → Deploy latest commit**). Confirm in the tailnet console that the online node has exactly `tag:render`. Set Render health check to **`/health/ready`**. Request `/health/live` (process only), then `/health/ready` (bounded EF `CanConnectAsync` — SQL/TLS/login, not a schema check). Do not test by placing orders or replaying payments. If the Windows PC goes offline after startup, liveness can remain healthy while readiness fails; Render may restart an unhealthy instance. Restore the path and confirm readiness returns. No application write retries were added.

| Failure | Check without revealing secrets |
|---|---|
| Missing runtime setting / pin | Correct Web Service, spelling, double underscore, file name, nonblank secret, active deploy. Local user-secrets do not reach Docker. |
| Tailscale auth/socket timeout | Key expiry, ephemeral/reusable/tag settings, approval, outbound HTTPS/control and relay reachability. Verify the node in the admin console. |
| Upstream TCP probe timed out | Windows PC awake, Tailscale online, exact grant, firewall interface, fixed listener `Get-NetTCPConnection -State Listen -LocalPort 1433`. A passing local Windows test does not prove the Render path. |
| TCP passed but readiness failed | Check TDS 8.0 support, selected server leaf vs. mounted pin, PEM readability, SQL service private-key access, login mapping and database availability. Do not dump environment variables or connection strings. |
| Required tunnel process stopped | Supervisor terminates the other processes. Inspect Render lifecycle events and resource pressure; a new container authenticates afresh. Do not publish 1055/14330 as a workaround. |

**Auth key rotation:** create a replacement with the same restricted settings, replace only `TS_AUTHKEY` in Render, redeploy, verify the new node/tag and readiness, then revoke the old key and remove stale nodes. Revoking a key alone does not remove already-authorized nodes. If compromised, revoke immediately and remove affected nodes before re-enrollment. To roll back, restore a reviewed image and its matching network, certificate and secret settings; do not fall back to a public SQL endpoint. No deployment, database mutation or migration is part of this preparation.
