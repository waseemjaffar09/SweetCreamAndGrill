using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;

namespace SweetCreamAndGrill.API.Extensions;

internal static class HostingConfiguration
{
    public static void ConfigureHosting(this WebApplicationBuilder builder)
    {
        if (builder.Configuration["Application:PublicUrl"] is { } publicUrl)
        {
            if (!Uri.TryCreate(publicUrl, UriKind.Absolute, out var origin) || origin.Scheme != Uri.UriSchemeHttps ||
                origin.UserInfo.Length != 0 || origin.PathAndQuery != "/" || origin.Fragment.Length != 0)
                throw new InvalidOperationException("Application:PublicUrl must be an HTTPS origin without a path.");
            if (!builder.Configuration.GetSection("Authentication:TrustedOrigins").GetChildren().Any())
                builder.Configuration["Authentication:TrustedOrigins:0"] = origin.GetLeftPart(UriPartial.Authority);
        }

        if (builder.Configuration["PORT"] is { } portValue)
        {
            if (!int.TryParse(portValue, out var port) || port is < 1 or > 65535)
                throw new InvalidOperationException("PORT must be a valid TCP port.");
            builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
        }

        if (builder.Configuration["DataProtection:KeyPath"] is { } keyPath)
        {
            if (!Path.IsPathFullyQualified(keyPath)) throw new InvalidOperationException("DataProtection:KeyPath must be absolute.");
            builder.Services.AddDataProtection().SetApplicationName("SweetCreamAndGrill")
                .PersistKeysToFileSystem(Directory.CreateDirectory(keyPath));
        }

        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedFor;
            options.ForwardLimit = 1;
            foreach (var value in builder.Configuration.GetSection("ReverseProxy:KnownNetworks").Get<string[]>() ?? [])
            {
                if (!System.Net.IPNetwork.TryParse(value, out var network) || network.PrefixLength == 0)
                    throw new InvalidOperationException("ReverseProxy:KnownNetworks requires explicit trusted proxy CIDRs.");
                options.KnownIPNetworks.Add(network);
            }
        });
    }

    public static void MapAngularClient(this WebApplication app)
    {
        var index = app.Environment.WebRootFileProvider.GetFileInfo("index.html");
        if (!index.Exists || index.PhysicalPath is not { } file) return;

        app.MapFallback(async context =>
        {
            var path = context.Request.Path;
            if (path.StartsWithSegments("/api") || path.StartsWithSegments("/hubs") || path.StartsWithSegments("/health"))
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }
            context.Response.ContentType = "text/html; charset=utf-8";
            context.Response.Headers.CacheControl = "no-cache";
            context.Response.ContentLength = index.Length;
            if (!HttpMethods.IsHead(context.Request.Method)) await context.Response.SendFileAsync(file, context.RequestAborted);
        }).WithMetadata(new HttpMethodMetadata([HttpMethods.Get, HttpMethods.Head])).AllowAnonymous();
    }
}
