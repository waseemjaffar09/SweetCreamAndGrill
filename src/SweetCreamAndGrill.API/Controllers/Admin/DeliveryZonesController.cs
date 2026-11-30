using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Application.Features.Authentication;
using SweetCreamAndGrill.Application.Features.Delivery;

namespace SweetCreamAndGrill.API.Controllers.Admin;

[ApiController,ApiVersion("1.0"),Route("api/v{version:apiVersion}/admin/delivery-zones"),Authorize(Policy=Permissions.ManageRestaurant)]
public sealed class DeliveryZonesController(IDeliveryZones zones) : ControllerBase
{
    public sealed record StatusInput(bool IsActive);
    [HttpGet] public Task<ZoneDto[]> List(CancellationToken ct) => zones.Zones(null,ct);
    [HttpGet("{id:guid}")] public async Task<ZoneDto> Get(Guid id,CancellationToken ct) => (await zones.Zones(id,ct)).SingleOrDefault() ?? throw new NotFoundException("Delivery zone",id);
    [HttpPost] public async Task<IActionResult> Create(ZoneInput input,CancellationToken ct)
    {
        var id = await zones.SaveZone(null,input,null,ct);
        return CreatedAtAction(nameof(Get),new {id,version="1"},new {id});
    }
    [HttpPut("{id:guid}")] public async Task<IActionResult> Update(Guid id,ZoneInput input,[FromQuery] DateTimeOffset revision,CancellationToken ct) { await zones.SaveZone(id,input,revision,ct); return NoContent(); }
    [HttpPatch("{id:guid}/status")] public async Task<IActionResult> Status(Guid id,StatusInput input,CancellationToken ct) { await zones.ZoneStatus(id,input.IsActive,ct); return NoContent(); }
    [HttpGet("{zoneId:guid}/postcodes")] public Task<PatternDto[]> Patterns(Guid zoneId,CancellationToken ct) => zones.Patterns(zoneId,ct);
    [HttpPost("{zoneId:guid}/postcodes")] public async Task<IActionResult> Add(Guid zoneId,PatternInput input,CancellationToken ct) => Ok(new {id=await zones.EditPattern(zoneId,null,input,ct)});
    [HttpPut("{zoneId:guid}/postcodes/{postcodeId:guid}")] public async Task<IActionResult> Edit(Guid zoneId,Guid postcodeId,PatternInput input,CancellationToken ct) { await zones.EditPattern(zoneId,postcodeId,input,ct); return NoContent(); }
    [HttpDelete("{zoneId:guid}/postcodes/{postcodeId:guid}")] public async Task<IActionResult> Remove(Guid zoneId,Guid postcodeId,CancellationToken ct) { await zones.EditPattern(zoneId,postcodeId,null,ct); return NoContent(); }
    [HttpPut("{zoneId:guid}/postcodes")] public async Task<IActionResult> Replace(Guid zoneId,PatternInput[] input,CancellationToken ct) { await zones.ReplacePatterns(zoneId,input,ct); return NoContent(); }
    [HttpGet("{zoneId:guid}/charges")] public Task<ChargeDto[]> Charges(Guid zoneId,CancellationToken ct) => zones.Charges(zoneId,ct);
    [HttpPut("{zoneId:guid}/charges")] public async Task<IActionResult> Charge(Guid zoneId,ChargeInput input,CancellationToken ct) { await zones.SaveCharge(zoneId,input,ct); return NoContent(); }
}