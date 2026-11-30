using Asp.Versioning;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SweetCreamAndGrill.Application.Features.Payments;
using SweetCreamAndGrill.Domain.Enums;

namespace SweetCreamAndGrill.API.Controllers;

[ApiController,ApiVersion("1.0"),Route("api/v{version:apiVersion}/payments"),AllowAnonymous,ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class PaymentsController(IPaymentOperations payments,IAntiforgery csrf,IConfiguration config) : ControllerBase
{
    [HttpGet("methods"),EnableRateLimiting("auth")] public Task<PaymentMethod[]> Methods(CancellationToken ct)=>payments.Methods(ct);
    private async Task<IActionResult> Session(Guid id,string action,CancellationToken ct)=>await BasketRequestGuard.RejectAsync(this,csrf,config) ?? Ok(await payments.Customer(id,Request.Cookies[OrdersController.Cookie(id)],action,ct));
    [HttpPost("~/api/v{version:apiVersion}/orders/{orderId:guid}/payments/intent"),EnableRateLimiting("auth")] public Task<IActionResult> Intent(Guid orderId,CancellationToken ct)=>Session(orderId,"intent",ct);
    [HttpPost("~/api/v{version:apiVersion}/orders/{orderId:guid}/payments/retry"),EnableRateLimiting("auth")] public Task<IActionResult> Retry(Guid orderId,CancellationToken ct)=>Session(orderId,"retry",ct);
    [HttpPost("~/api/v{version:apiVersion}/orders/{orderId:guid}/payments/cancel"),EnableRateLimiting("auth")] public Task<IActionResult> Cancel(Guid orderId,CancellationToken ct)=>Session(orderId,"cancel",ct);
    [HttpGet("~/api/v{version:apiVersion}/orders/{orderId:guid}/payments/status"),EnableRateLimiting("auth")] public Task<IActionResult> Status(Guid orderId,CancellationToken ct)=>Session(orderId,"status",ct);
    [HttpPost("webhooks/stripe"),RequestSizeLimit(262144),IgnoreAntiforgeryToken]
    public async Task<IActionResult> Webhook(CancellationToken ct) { if(!Request.IsHttps) return Problem(statusCode:403); using var reader=new StreamReader(Request.Body,System.Text.Encoding.UTF8,false,4096,true); await payments.Webhook(await reader.ReadToEndAsync(ct),Request.Headers["Stripe-Signature"].ToString(),ct); return Ok(); }
}