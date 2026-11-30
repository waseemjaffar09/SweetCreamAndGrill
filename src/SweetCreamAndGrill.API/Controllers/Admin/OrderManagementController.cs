using Asp.Versioning;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SweetCreamAndGrill.Application.Features.Authentication;
using SweetCreamAndGrill.Application.Features.Menus;
using SweetCreamAndGrill.Application.Features.Orders;

namespace SweetCreamAndGrill.API.Controllers.Admin;

[ApiController,ApiVersion("1.0"),Route("api/v{version:apiVersion}/admin/orders"),Authorize(Policy=Permissions.ManageOrders),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class OrderManagementController(IOrderManagement service,IAntiforgery csrf,IConfiguration config):ControllerBase
{
    [HttpGet] public Task<Page<OperationalOrder>> List([FromQuery]OrderFilter f,CancellationToken ct)=>service.List(f,false,ct);
    [HttpGet("live")] public Task<Page<OperationalOrder>> Live([FromQuery]OrderFilter f,CancellationToken ct)=>service.List(f,true,ct);
    [HttpGet("{id:guid}")] public async Task<ManagedOrder> Details(Guid id,CancellationToken ct){var result=await service.Details(id,ct);Response.Headers.ETag=$"\"{result.Version}\"";return result;}
    [HttpGet("{id:guid}/history")] public Task<HistoryEntry[]> History(Guid id,CancellationToken ct)=>service.History(id,ct);
    private async Task<IActionResult> Act(Guid id,string action,OrderActionInput input,CancellationToken ct){if(await BasketRequestGuard.RejectAsync(this,csrf,config) is {} denied)return denied;await service.Act(id,action,input,Request.Headers.IfMatch.FirstOrDefault(),ct);return NoContent();}
    [HttpPost("{id:guid}/accept")]public Task<IActionResult> Accept(Guid id,OrderActionInput x,CancellationToken ct)=>Act(id,"accept",x,ct);
    [HttpPost("{id:guid}/reject")]public Task<IActionResult> Reject(Guid id,OrderActionInput x,CancellationToken ct)=>Act(id,"reject",x,ct);
    [HttpPost("{id:guid}/start-preparation")]public Task<IActionResult> Prepare(Guid id,CancellationToken ct)=>Act(id,"start-preparation",new(),ct);
    [HttpPost("{id:guid}/ready-for-collection")]public Task<IActionResult> Ready(Guid id,CancellationToken ct)=>Act(id,"ready-for-collection",new(),ct);
    [HttpPost("{id:guid}/out-for-delivery")]public Task<IActionResult> Dispatch(Guid id,OrderActionInput x,CancellationToken ct)=>Act(id,"out-for-delivery",x,ct);
    [HttpPost("{id:guid}/complete")]public Task<IActionResult> Complete(Guid id,OrderActionInput x,CancellationToken ct)=>Act(id,"complete",x,ct);
    [Authorize(Roles=Roles.Admin),HttpPost("{id:guid}/cancel")]public Task<IActionResult> Cancel(Guid id,OrderActionInput x,CancellationToken ct)=>Act(id,"cancel",x,ct);
    [HttpPost("{id:guid}/confirm-cash-payment")]public Task<IActionResult> Cash(Guid id,CancellationToken ct)=>Act(id,"confirm-cash-payment",new(),ct);
    [Authorize(Policy=Permissions.ViewReports),HttpGet("~/api/v{version:apiVersion}/admin/dashboard/summary")]public Task<DashboardSummary> Summary(CancellationToken ct,string? period=null,DateOnly? from=null,DateOnly? through=null)=>service.Summary(true,ct,period,from,through);
    [HttpGet("~/api/v{version:apiVersion}/admin/dashboard/operations")]public Task<DashboardSummary> Operations(CancellationToken ct,string? period=null,DateOnly? from=null,DateOnly? through=null)=>service.Summary(false,ct,period,from,through);
}