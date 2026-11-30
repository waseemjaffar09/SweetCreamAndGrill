using System.ComponentModel.DataAnnotations;
using Asp.Versioning;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SweetCreamAndGrill.Application.Features.Cart;
using SweetCreamAndGrill.Application.Features.Delivery;
using SweetCreamAndGrill.Domain.Enums;

namespace SweetCreamAndGrill.API.Controllers;

[ApiController,ApiVersion("1.0"),Route("api/v{version:apiVersion}/cart"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class CartController(ICartService service,IAntiforgery csrf,IConfiguration config) : ControllerBase
{
    public sealed record CodeInput([Required,MaxLength(50)] string Code);
    public sealed record QuantityInput([Range(1,1000)] int Quantity);
    public sealed record AcceptInput([Required,StringLength(64,MinimumLength=64)] string QuoteId);
    private const string Cookie = "scg-basket", LegacyCookie = "scg-cart";
    private static CookieOptions Options(DateTimeOffset? expires = null,string path = "/api/v1") => new() { HttpOnly=true,Secure=true,SameSite=SameSiteMode.Strict,Path=path,Expires=expires };
    private async Task<IActionResult> Run(CartCommand cmd,CancellationToken ct)
    {
        if (await BasketRequestGuard.RejectAsync(this,csrf,config) is {} rejected) return rejected;
        var legacy = Request.Cookies[LegacyCookie];
        var token = Request.Cookies[Cookie] ?? legacy;
        var result = await service.ExecuteAsync(cmd,token,Request.Headers.IfMatch.FirstOrDefault(),ct);
        if (legacy != null && (result.ClearCookie || User.Identity?.IsAuthenticated != true)) Response.Cookies.Delete(LegacyCookie,Options(path:"/api/v1/cart"));
        if (result.ClearCookie) Response.Cookies.Delete(Cookie,Options());
        else if (User.Identity?.IsAuthenticated != true && (result.Cookie ?? token) is {} secret && (legacy != null || cmd.Action is not (CartAction.Get or CartAction.Validate or CartAction.DeliveryQuote))) Response.Cookies.Append(Cookie,secret,Options(result.Response.ExpiresAtUtc));
        Response.Headers.ETag = $"\"{result.Response.ConcurrencyVersion}\"";
        return Ok(result.Response);
    }
    [AllowAnonymous,HttpGet] public Task<IActionResult> Get(CancellationToken ct) => Run(new(CartAction.Get),ct);
    [AllowAnonymous,HttpPost("~/api/v{version:apiVersion}/delivery/quote"),EnableRateLimiting("auth")]
    public Task<IActionResult> DeliveryQuote(DeliveryQuoteRequest input,CancellationToken ct) => Run(new(CartAction.DeliveryQuote,Fulfillment:new(OrderType.Delivery,input.RequestedFulfillmentAtUtc,input.Postcode)),ct);
    [AllowAnonymous,HttpPost] public Task<IActionResult> Create(CancellationToken ct) => Run(new(CartAction.Create),ct);
    [AllowAnonymous,HttpPost("items")] public Task<IActionResult> Add(ItemInput x,CancellationToken ct) => Run(new(CartAction.Add,Input:x),ct);
    [AllowAnonymous,HttpPut("items/{itemId:guid}")] public Task<IActionResult> Update(Guid itemId,ItemInput x,CancellationToken ct) => Run(new(CartAction.Update,itemId,x),ct);
    [AllowAnonymous,HttpPatch("items/{itemId:guid}/quantity")] public Task<IActionResult> Quantity(Guid itemId,QuantityInput x,CancellationToken ct) => Run(new(CartAction.Quantity,itemId,Quantity:x.Quantity),ct);
    [AllowAnonymous,HttpDelete("items/{itemId:guid}")] public Task<IActionResult> Remove(Guid itemId,CancellationToken ct) => Run(new(CartAction.Remove,itemId),ct);
    [AllowAnonymous,HttpDelete("items")] public Task<IActionResult> Clear(CancellationToken ct) => Run(new(CartAction.Clear),ct);
    [AllowAnonymous,HttpPut("fulfillment")] public Task<IActionResult> Fulfillment(FulfillmentInput x,CancellationToken ct) => Run(new(CartAction.Fulfillment,Fulfillment:x),ct);
    [AllowAnonymous,HttpPost("coupons"),EnableRateLimiting("auth")] public Task<IActionResult> Apply(CodeInput x,CancellationToken ct) => Run(new(CartAction.Coupon,Coupon:x.Code),ct);
    [AllowAnonymous,HttpDelete("coupons")] public Task<IActionResult> RemoveCode(CancellationToken ct) => Run(new(CartAction.RemoveCoupon),ct);
    [AllowAnonymous,HttpPost("validate")] public Task<IActionResult> Validate(CancellationToken ct) => Run(new(CartAction.Validate),ct);
    [AllowAnonymous,HttpPost("accept-price-changes")] public Task<IActionResult> Accept(AcceptInput x,CancellationToken ct) => Run(new(CartAction.Accept,QuoteId:x.QuoteId),ct);
    [Authorize,HttpPost("merge")] public Task<IActionResult> Merge(CancellationToken ct) => Run(new(CartAction.Merge),ct);
}