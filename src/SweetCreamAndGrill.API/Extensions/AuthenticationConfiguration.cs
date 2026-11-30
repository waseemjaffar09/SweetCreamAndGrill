using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using SweetCreamAndGrill.Application.Features.Authentication;
using SweetCreamAndGrill.Infrastructure.Identity;

namespace SweetCreamAndGrill.API.Extensions;

internal sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUserService
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;
    private Guid? Id(string claim) => Guid.TryParse(Principal?.FindFirstValue(claim), out var id) ? id : null;
    public Guid? UserId => Id("sub");
    public Guid? SessionId => Id("sid");
    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;
    public IReadOnlyList<string> AssignedRoles => Principal?.FindAll("role").Select(c => c.Value).ToArray() ?? [];
}

internal static class AuthenticationConfiguration
{
    public static void AddApiAuthentication(this WebApplicationBuilder builder)
    {
        var s = builder.Services;
        s.AddAccountServices(builder.Configuration, builder.Environment.IsDevelopment());
        var validation = new AccessTokens(builder.Configuration).Validation();
        s.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
        {
            o.MapInboundClaims = false;
            o.IncludeErrorDetails = false;
            o.TokenValidationParameters = validation;
            o.Events = new JwtBearerEvents { OnTokenValidated = async c =>
            {
                if (!Guid.TryParse(c.Principal?.FindFirstValue("sub"), out var id) || !Guid.TryParse(c.Principal?.FindFirstValue("sid"), out var session) ||
                    (!builder.Environment.IsDevelopment() && c.Principal!.IsInRole(Roles.Admin)) ||
                    !await c.HttpContext.RequestServices.GetRequiredService<IAuthService>().SessionActiveAsync(id, session, c.HttpContext.RequestAborted)) { c.Fail("Session unavailable"); return; }
                if(c.Request.Path.StartsWithSegments("/api/v1/admin/orders") || c.Request.Path.StartsWithSegments("/api/v1/admin/dashboard") || c.Request.Path.StartsWithSegments("/hubs/orders")) {
                    var profile=await c.HttpContext.RequestServices.GetRequiredService<IAuthService>().GetCurrentUserAsync(id,c.HttpContext.RequestAborted);
                    if(profile is not {IsActive:true} || c.Principal!.FindAll("role").Any(role=>!profile.Roles.Contains(role.Value)))c.Fail("Role membership changed.");
                }
            } };
        });
        s.AddAuthorization(o =>
        {
            o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
            o.AddPolicy("ManagePayments",policy=>policy.RequireRole(Roles.Admin));
            foreach (var p in new[] { Permissions.ManageUsers, Permissions.ManageRestaurant, Permissions.ManageMenu, Permissions.ManageOffers, Permissions.ViewReports }) o.AddPolicy(p, policy => policy.RequireRole(Roles.Admin));
            foreach (var p in new[] { Permissions.ManageOrders, Permissions.ManageProductAvailability }) o.AddPolicy(p, policy => policy.RequireRole(Roles.Admin, Roles.Staff));
        });
        s.AddHttpContextAccessor();
        s.AddScoped<ICurrentUserService, CurrentUser>();
        s.AddAntiforgery(o => { o.HeaderName = "X-CSRF-TOKEN"; o.Cookie.Name = "__Host-scg-csrf"; o.Cookie.HttpOnly = true; o.Cookie.Path = "/"; o.Cookie.SecurePolicy = CookieSecurePolicy.Always; o.Cookie.SameSite = SameSiteMode.Strict; });
        s.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = 429;
            var limit = Math.Clamp(builder.Configuration.GetValue("Identity:RequestsPerMinute", 12), 1, 100);
            o.AddPolicy("auth", ctx => RateLimitPartition.GetFixedWindowLimiter(ctx.User.FindFirstValue("sub") ?? ctx.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new FixedWindowRateLimiterOptions { PermitLimit = limit, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
            o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext,string>(ctx => ctx.Request.Path.StartsWithSegments("/api/v1/auth") ? RateLimitPartition.GetFixedWindowLimiter("auth-total", _ => new FixedWindowRateLimiterOptions { PermitLimit = limit * 20, Window = TimeSpan.FromMinutes(1) }) : RateLimitPartition.GetNoLimiter("other"));
        });
        s.AddOpenApi("v1", o => o.AddDocumentTransformer((doc, _, _) =>
        {
            doc.Components ??= new();
            doc.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            doc.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme { Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT" };
            foreach (var path in doc.Paths.Where(p => p.Key.Contains("/admin/") || p.Key.EndsWith("/me") || p.Key.EndsWith("/change-password")))
                foreach (var op in path.Value.Operations!.Values) op.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", doc)] = [] }];
            return Task.CompletedTask;
        }));
    }
}