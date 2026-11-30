FROM tailscale/tailscale:v1.104.7 AS tailscale
FROM node:24-bookworm-slim AS client
WORKDIR /client
COPY src/SweetCreamAndGrill.Client/package*.json ./
RUN npm install --global npm@11.20.0 && npm ci --no-audit --no-fund
COPY src/SweetCreamAndGrill.Client/ ./
RUN npm run build -- --configuration production && test -s dist/SweetCreamAndGrill.Client/browser/index.html

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS publish
WORKDIR /source
COPY src/SweetCreamAndGrill.Domain/*.csproj src/SweetCreamAndGrill.Domain/
COPY src/SweetCreamAndGrill.Application/*.csproj src/SweetCreamAndGrill.Application/
COPY src/SweetCreamAndGrill.Infrastructure/*.csproj src/SweetCreamAndGrill.Infrastructure/
COPY src/SweetCreamAndGrill.API/*.csproj src/SweetCreamAndGrill.API/
RUN dotnet restore src/SweetCreamAndGrill.API/SweetCreamAndGrill.API.csproj
COPY src/SweetCreamAndGrill.Domain/ src/SweetCreamAndGrill.Domain/
COPY src/SweetCreamAndGrill.Application/ src/SweetCreamAndGrill.Application/
COPY src/SweetCreamAndGrill.Infrastructure/ src/SweetCreamAndGrill.Infrastructure/
COPY src/SweetCreamAndGrill.API/ src/SweetCreamAndGrill.API/
RUN dotnet publish src/SweetCreamAndGrill.API/SweetCreamAndGrill.API.csproj -c Release --no-restore -p:UseAppHost=false -o /out
COPY scripts/SqlForwarder/ scripts/SqlForwarder/
RUN dotnet publish scripts/SqlForwarder/SqlForwarder.csproj -c Release -p:UseAppHost=false -o /forwarder

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_ENVIRONMENT=Production PORT=10000 \
	ImageStorage__RootPath=/var/data/images DataProtection__KeyPath=/var/data/keys \
	XDG_DATA_HOME=/home/app/.local/share
RUN mkdir -p /var/data /home/app/.local/share && chown app:app /var/data /home/app/.local/share
RUN install -d -m 0755 -o app -g app /var/data/images
COPY --chown=app:app DeploymentImages/ /var/data/images/
COPY --from=publish /out/ ./
COPY --from=client /client/dist/SweetCreamAndGrill.Client/browser/ ./wwwroot/
COPY --from=client /client/dist/SweetCreamAndGrill.Client/3rdpartylicenses.txt ./angular-3rdpartylicenses.txt
COPY --from=tailscale /usr/local/bin/tailscale /usr/local/bin/tailscaled /usr/local/bin/
COPY --from=publish /forwarder/ /opt/sql-forwarder/
COPY --chmod=0555 scripts/docker-entrypoint.sh /usr/local/bin/docker-entrypoint.sh
USER $APP_UID
RUN set -eu; test -w /var/data/images; test -x /var/data/images; \
	cd /var/data/images; \
	checked=$(find . -name '*.webp' -exec sh -ec 'for image do \
		test ! -L "$image" && test -f "$image" && test -s "$image" && test -r "$image" || \
			{ printf "Invalid staged demo WebP (expected readable, nonempty regular file): %s\n" "$image" >&2; exit 1; }; \
		printf "%s (%s bytes)\n" "$image" "$(stat -c %s -- "$image")" >&2; printf x; \
	done' sh {} +); \
	printf 'Staged demo WebPs: %s\n' "${#checked}"; \
	test -n "$checked" || { echo 'No .webp files copied; check the deployed commit and Docker context.' >&2; exit 1; }
RUN tailscale version && tailscaled --version && bash -n /usr/local/bin/docker-entrypoint.sh && dotnet /opt/sql-forwarder/SqlForwarder.dll --check
# Offline startup contract checks, without a key, certificate, SQL login or tailnet access.
RUN set -eu; \
	status='{"BackendState":"Running","Self":{"HostName":"sweetcream-render","Online":true,"TailscaleIPs":["100.64.0.1"]}}'; \
	printf '%s' "$status" | dotnet /opt/sql-forwarder/SqlForwarder.dll --check-status sweetcream-render; \
	if printf '%s' "$status" | dotnet /opt/sql-forwarder/SqlForwarder.dll --check-status wrong-host; then exit 1; fi; \
	if msg=$(SQL_TUNNEL_ENABLED=false /usr/local/bin/docker-entrypoint.sh 2>&1); then exit 1; fi; \
	printf '%s' "$msg" | grep -q 'SQL tunnel cannot be disabled'; \
	if msg=$(env -u SQL_TUNNEL_ENABLED -u TS_AUTHKEY /usr/local/bin/docker-entrypoint.sh 2>&1); then exit 1; fi; \
	printf '%s' "$msg" | grep -q 'Missing runtime setting: TS_AUTHKEY'
EXPOSE 10000
ENTRYPOINT ["/usr/local/bin/docker-entrypoint.sh"]
