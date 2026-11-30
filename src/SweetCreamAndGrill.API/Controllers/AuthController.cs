using Asp.Versioning;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SweetCreamAndGrill.Application.Features.Authentication;

namespace SweetCreamAndGrill.API.Controllers;

[ApiController, ApiVersion("1.0"), Route("api/v{version:apiVersion}/auth"), EnableRateLimiting("auth"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthController(IAuthService auth, ICurrentUserService current, IAntiforgery csrf, IConfiguration config) : ControllerBase
{
    private const string Cookie = "__Secure-scg-refresh";
    private static CookieOptions Options(DateTimeOffset? expires = null) => new() { Secure = true, HttpOnly = true, SameSite = SameSiteMode.Strict, Path = "/api/v1/auth", Expires = expires };
    private bool Trusted() => Request.IsHttps && (!Request.Headers.TryGetValue("Origin", out var origin) || (origin.Count == 1 && (config.GetSection("Authentication:TrustedOrigins").Get<string[]>() ?? []).Contains(origin[0], StringComparer.OrdinalIgnoreCase)));
    private async Task<bool> CheckCsrf()
    {
        if (!Trusted()) return false;
        try { await csrf.ValidateRequestAsync(HttpContext); return true; }
        catch (AntiforgeryValidationException) { return false; }
    }
    private IActionResult Session(BrowserSession? result)
    {
        if (result == null) return Problem(statusCode: 401, detail: "Authentication failed.");
        Response.Cookies.Append(Cookie, result.RefreshSecret, Options(result.RefreshExpiresAtUtc));
        return Ok(result.Response);
    }
    [AllowAnonymous, HttpGet("csrf")]
    public IActionResult Csrf() => Trusted() ? Ok(new { requestToken = csrf.GetAndStoreTokens(HttpContext).RequestToken }) : Problem(statusCode: 403);
    [AllowAnonymous, HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
    {
        if (!Trusted()) return Problem(statusCode: 403);
        await auth.RegisterCustomerAsync(request, ct);
        return Accepted();
    }
    [AllowAnonymous, HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct) => Trusted() ? Session(await auth.LoginAsync(request, ct)) : Problem(statusCode: 403);
    [AllowAnonymous, HttpPost("refresh")]
    public async Task<IActionResult> Refresh(CancellationToken ct) => await CheckCsrf() ? Session(await auth.RefreshTokenAsync(Request.Cookies[Cookie] ?? "", ct)) : Problem(statusCode: 403);
    [AllowAnonymous, HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        if (!await CheckCsrf()) return Problem(statusCode: 403);
        await auth.LogoutAsync(Request.Cookies[Cookie] ?? "", ct);
        Response.Cookies.Delete(Cookie, Options());
        return NoContent();
    }
    [Authorize, HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct) => Ok(await auth.GetCurrentUserAsync(current.UserId!.Value, ct));
    [Authorize, HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken ct)
    {
        if (!await CheckCsrf()) return Problem(statusCode: 403);
        if (!await auth.ChangePasswordAsync(current.UserId!.Value, request, ct)) return Problem(statusCode: 400, detail: "Password change was not accepted.");
        Response.Cookies.Delete(Cookie, Options());
        return NoContent();
    }
}