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

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_ENVIRONMENT=Production PORT=10000 \
	ImageStorage__RootPath=/var/data/images DataProtection__KeyPath=/var/data/keys \
	XDG_DATA_HOME=/home/app/.local/share
RUN mkdir -p /var/data /home/app/.local/share && chown app:app /var/data /home/app/.local/share
COPY --from=publish /out/ ./
COPY --from=client /client/dist/SweetCreamAndGrill.Client/browser/ ./wwwroot/
COPY --from=client /client/dist/SweetCreamAndGrill.Client/3rdpartylicenses.txt ./angular-3rdpartylicenses.txt
USER $APP_UID
EXPOSE 10000
ENTRYPOINT ["dotnet", "SweetCreamAndGrill.API.dll"]
