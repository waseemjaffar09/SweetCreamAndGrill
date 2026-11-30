using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;

namespace SweetCreamAndGrill.API.Controllers;

internal static class BasketRequestGuard
{
    internal static async Task<IActionResult?> RejectAsync(ControllerBase api,IAntiforgery csrf,IConfiguration config)
    {
        var request = api.Request;
        if (!request.IsHttps) return api.Problem(statusCode:403);
        if (request.Headers.ContainsKey("Authorization") && api.User.Identity?.IsAuthenticated != true) return api.Unauthorized();
        if (HttpMethods.IsGet(request.Method)) return null;
        if (request.Headers.TryGetValue("Origin",out var origin) && (origin.Count != 1 || !(config.GetSection("Authentication:TrustedOrigins").Get<string[]>() ?? []).Contains(origin[0],StringComparer.OrdinalIgnoreCase))) return api.Problem(statusCode:403);
        try { await csrf.ValidateRequestAsync(api.HttpContext); } catch (AntiforgeryValidationException) { return api.Problem(statusCode:403); }
        return null;
    }
}