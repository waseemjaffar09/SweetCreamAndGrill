using Asp.Versioning;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SweetCreamAndGrill.Application.Features.Checkout;

namespace SweetCreamAndGrill.API.Controllers;

[ApiController,ApiVersion("1.0"),Route("api/v{version:apiVersion}/checkout"),AllowAnonymous,EnableRateLimiting("auth"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class CheckoutController(ICheckoutService checkout,IAntiforgery csrf,IConfiguration config) : ControllerBase
{
    [HttpPost("preview")]
    public async Task<IActionResult> Preview(CheckoutInput input,CancellationToken ct) => await BasketRequestGuard.RejectAsync(this,csrf,config) ?? Ok(await checkout.PreviewAsync(input,Request.Cookies["scg-basket"],ct));

    [HttpPost("place-order")]
    public async Task<IActionResult> Place(PlaceInput input,[FromHeader(Name="Idempotency-Key")] string key,CancellationToken ct)
    {
        if (await BasketRequestGuard.RejectAsync(this,csrf,config) is {} rejected) return rejected;
        var result = await checkout.PlaceAsync(input,key,Request.Cookies["scg-basket"],ct);
        if (result.ConflictCode != null) return Problem(statusCode:409,title:"Review checkout before placing the order.",extensions:new Dictionary<string,object?> { ["code"]=result.ConflictCode,["checkout"]=result.UpdatedCheckout });
        var order = result.Order!; var id = order.Summary.OrderId;
        if (result.GuestSecret != null) Response.Cookies.Append(OrdersController.Cookie(id),result.GuestSecret,new CookieOptions { HttpOnly=true,Secure=true,SameSite=SameSiteMode.Strict,Path=$"/api/v1/orders/{id:D}",Expires=result.GuestExpires });
        return result.Replay ? Ok(order) : CreatedAtAction(nameof(OrdersController.Get),"Orders",new {version="1",id},order);
    }
}