using Asp.Versioning;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Serilog;
using Serilog.Events;
using SweetCreamAndGrill.API.ExceptionHandling;
using SweetCreamAndGrill.API.Health;
using SweetCreamAndGrill.API.Middleware;

namespace SweetCreamAndGrill.API.Extensions;

internal static class ApiConfiguration
{
    public static void AddApiServices(this WebApplicationBuilder builder)
    {
        var services = builder.Services;
        var config = builder.Configuration;
        services.AddSignalR(o=>{o.MaximumReceiveMessageSize=Math.Clamp(config.GetValue("Notifications:MaxMessageBytes",4096),4096,32768);var keepAlive=Math.Clamp(config.GetValue("Notifications:KeepAliveSeconds",10),5,30);o.KeepAliveInterval=TimeSpan.FromSeconds(keepAlive);o.ClientTimeoutInterval=TimeSpan.FromSeconds(Math.Clamp(config.GetValue("Notifications:ClientTimeoutSeconds",30),keepAlive*2,120));});
        services.AddSingleton<Notifications.TrackingTickets>();services.AddSingleton<Application.Features.Notifications.IOrderPublisher,Notifications.HubPublisher>();services.AddHostedService<Notifications.OrderDispatcher>();
        var imageLimit = Math.Clamp(config.GetValue("ImageStorage:MaxUploadSizeMb",10),1,32) * 1048576L;
        services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o => o.MultipartBodyLengthLimit = imageLimit);
        services.AddSerilog((provider, log) => log.ReadFrom.Configuration(config).ReadFrom.Services(provider)
            .Enrich.FromLogContext().Enrich.WithProperty("Application", "SweetCreamAndGrill")
            .Enrich.WithProperty("Environment", builder.Environment.EnvironmentName));
        services.AddControllers().ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = ApiProblems.InvalidModel);
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails(o => o.CustomizeProblemDetails = c => ApiProblems.Enrich(c.HttpContext, c.ProblemDetails));
        services.AddApiVersioning(o =>
        {
            o.DefaultApiVersion = new ApiVersion(1, 0);
            o.ReportApiVersions = true;
            o.ApiVersionReader = new UrlSegmentApiVersionReader();
        }).AddMvc().AddApiExplorer(o => { o.GroupNameFormat = "'v'VVV"; o.SubstituteApiVersionInUrl = true; });
        services.AddOpenApi("v1", o => o.AddDocumentTransformer((doc, _, _) =>
        {
            doc.Info.Title = "Sweet Cream & Grill API";
            doc.Info.Description = "Restaurant online ordering and administration API.";
            doc.Info.Version = "1.0";
            return Task.CompletedTask;
        }));
        services.AddCors(o => o.AddDefaultPolicy(p =>
        {
            var origins = config.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
            if (origins.Contains("*")) throw new InvalidOperationException("Explicit CORS origins are required.");
            p.WithOrigins(origins).WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
                .WithHeaders("Content-Type", "Authorization", "X-CSRF-TOKEN", CorrelationIdMiddleware.Header)
                .WithExposedHeaders(CorrelationIdMiddleware.Header);
        }));
        services.AddHealthChecks().AddCheck<DatabaseReadinessCheck>("database", tags: ["ready"],
            timeout: TimeSpan.FromSeconds(Math.Clamp(config.GetValue("HealthChecks:TimeoutSeconds", 3), 1, 10)));
    }

    public static void UseApiMiddleware(this WebApplication app)
    {
        app.UseForwardedHeaders();
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseSerilogRequestLogging(o => o.GetLevel = (ctx, _, ex) => ex != null || ctx.Response.StatusCode >= 500
            ? LogEventLevel.Warning : ctx.Request.Path.StartsWithSegments("/health") ? LogEventLevel.Debug : LogEventLevel.Information);
        app.UseExceptionHandler(new ExceptionHandlerOptions { SuppressDiagnosticsCallback = _ => true });
        app.UseStatusCodePages();
        if (!app.Environment.IsDevelopment()) app.UseHsts();
        app.UseHttpsRedirection();
        if (app.Environment.WebRootFileProvider.GetFileInfo("index.html").Exists) app.UseStaticFiles();
        app.Use(async (ctx,next)=>{if(ctx.Request.Path.StartsWithSegments("/hubs/orders")) {var origin=ctx.Request.Headers.Origin;var trusted=app.Configuration.GetSection("Authentication:TrustedOrigins").Get<string[]>()??[];if(!ctx.Request.IsHttps || ctx.Request.Query.ContainsKey("access_token") || origin.Count>0 && (origin.Count!=1 || !trusted.Contains(origin[0],StringComparer.OrdinalIgnoreCase))) {ctx.Response.StatusCode=403;return;}}await next();});
        app.UseRouting();
        app.Use(async (context,next) =>
        {
            // Apply to successes and authorization failures, including admin controllers
            // without an explicit ResponseCache attribute. Public immutable media is unaffected.
            if (context.Request.Path.StartsWithSegments("/api/v1/admin"))
                context.Response.OnStarting(() => { context.Response.Headers.CacheControl = "no-store"; return Task.CompletedTask; });
            await next();
        });
        app.UseCors();
        app.UseAuthentication();
        app.UseRateLimiter();
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi().AllowAnonymous();
            app.UseSwaggerUI(o => o.SwaggerEndpoint("../openapi/v1.json", "Sweet Cream & Grill v1"));
        }
        app.UseAuthorization();
        app.Use(async (context,next) =>
        {
            if (context.Request.HasFormContentType && context.GetEndpoint()?.Metadata.GetMetadata<Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor>()?.ControllerTypeInfo.AsType() == typeof(Controllers.Admin.ImageUploadsController))
            {
                var limit = (app.Services.GetRequiredService<SweetCreamAndGrill.Infrastructure.Images.ImageStorageSettings>().MaxUploadSizeMb * 1048576L) + 65536;
                var body = context.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>();
                if (body is { IsReadOnly: false }) body.MaxRequestBodySize = limit;
                if (context.Request.ContentLength > limit) { context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge; return; }
            }
            await next();
        });
        app.MapControllers();
        app.MapHub<Notifications.OrderHub>("/hubs/orders",o=>o.CloseOnAuthenticationExpiration=true).AllowAnonymous();
        var settings = app.Services.GetRequiredService<SweetCreamAndGrill.Infrastructure.Images.ImageStorageSettings>();
        app.MapGet(settings.PublicBaseUrl + "/{name}", (string name,HttpContext ctx,SweetCreamAndGrill.Application.Features.Images.IImageStorageService storage) =>
        {
            var file = storage.Open(settings.PublicBaseUrl + "/" + name);
            if (file == null) return Results.NotFound();
            ctx.Response.Headers.CacheControl = "public,max-age=31536000,immutable";
            ctx.Response.Headers.XContentTypeOptions = "nosniff";
            return Results.Stream(file,"image/webp");
        }).AllowAnonymous();
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
        app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = r => r.Tags.Contains("ready") }).AllowAnonymous();
    }
}