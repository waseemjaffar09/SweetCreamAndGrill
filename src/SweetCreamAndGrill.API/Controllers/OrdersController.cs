using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SweetCreamAndGrill.Application.Features.Orders;
using SweetCreamAndGrill.Domain.Enums;

namespace SweetCreamAndGrill.API.Controllers;

[ApiController,ApiVersion("1.0"),Route("api/v{version:apiVersion}/orders"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class OrdersController(ICustomerOrders orders) : ControllerBase
{
    internal static string Cookie(Guid id) => "scg-order-"+id.ToString("N");
    [Authorize,HttpGet] public Task<OrderSummary[]> History(CancellationToken ct,int page=1,int pageSize=20,OrderStatus? status=null,DateTimeOffset? from=null,DateTimeOffset? to=null) => orders.History(page,pageSize,status,from,to,ct);
    private IActionResult? Denied() => !Request.IsHttps ? Problem(statusCode:403) : Request.Headers.ContainsKey("Authorization") && User.Identity?.IsAuthenticated != true ? Unauthorized() : null;
    [AllowAnonymous,HttpPost("{id:guid}/tracking-ticket"),EnableRateLimiting("auth")]
    public async Task<IActionResult> Ticket(Guid id,[FromServices] Notifications.TrackingTickets tickets,[FromServices] Microsoft.AspNetCore.Antiforgery.IAntiforgery csrf,[FromServices] IConfiguration config,CancellationToken ct)
    {
        if(await BasketRequestGuard.RejectAsync(this,csrf,config) is {} denied)return denied;
        var guest=Request.Cookies[Cookie(id)];if(guest==null || User.Identity?.IsAuthenticated==true)return Forbid();await orders.Status(id,guest,ct);return Ok(new {ticket=tickets.Issue(id,guest)});
    }
    [AllowAnonymous,HttpGet("{id:guid}"),EnableRateLimiting("auth")] public async Task<IActionResult> Get(Guid id,CancellationToken ct) => Denied() ?? Ok(await orders.Details(id,Request.Cookies[Cookie(id)],ct));
    [AllowAnonymous,HttpGet("{id:guid}/status"),EnableRateLimiting("auth")] public async Task<IActionResult> Status(Guid id,CancellationToken ct) => Denied() ?? Ok(await orders.Status(id,Request.Cookies[Cookie(id)],ct));
}