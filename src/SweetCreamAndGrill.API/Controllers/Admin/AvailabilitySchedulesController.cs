using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SweetCreamAndGrill.Application.Features.Authentication;
using SweetCreamAndGrill.Application.Features.Menus;

namespace SweetCreamAndGrill.API.Controllers.Admin;

[ApiController,ApiVersion("1.0"),Authorize(Policy=Permissions.ManageMenu),Route("api/v{version:apiVersion}/admin")]
public sealed class AvailabilitySchedulesController(ICatalogueSchedules schedules) : ControllerBase
{
    [HttpGet("menus/{id:guid}/availability-schedules")] public Task<ScheduleInput[]> Menu(Guid id,CancellationToken ct) => schedules.ReadAsync(id,true,ct);
    [HttpGet("products/{id:guid}/availability-schedules")] public Task<ScheduleInput[]> Product(Guid id,CancellationToken ct) => schedules.ReadAsync(id,false,ct);
    [HttpPut("menus/{id:guid}/availability-schedules")] public async Task<IActionResult> Menu(Guid id,ScheduleReplacement request,CancellationToken ct) { await schedules.ReplaceAsync(id,true,request,ct); return NoContent(); }
    [HttpPut("products/{id:guid}/availability-schedules")] public async Task<IActionResult> Product(Guid id,ScheduleReplacement request,CancellationToken ct) { await schedules.ReplaceAsync(id,false,request,ct); return NoContent(); }
}