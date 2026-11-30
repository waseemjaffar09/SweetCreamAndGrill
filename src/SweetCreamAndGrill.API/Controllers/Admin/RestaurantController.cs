using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SweetCreamAndGrill.Application.Features.Authentication;
using SweetCreamAndGrill.Application.Features.Restaurant.DTOs;
using SweetCreamAndGrill.Application.Features.Restaurant.Services;

namespace SweetCreamAndGrill.API.Controllers.Admin;

[ApiController, ApiVersion("1.0"), Authorize(Policy = Permissions.ManageRestaurant), Route("api/v{version:apiVersion}/admin/restaurant")]
public sealed class RestaurantController(RestaurantService restaurant) : ControllerBase
{
    [HttpGet]
    public Task<RestaurantResponse> Get(CancellationToken ct) => restaurant.InfoAsync(ct);
    [HttpPost("provision")]
    public async Task<IActionResult> Provision(UpdateRestaurantRequest request, CancellationToken ct) => Ok(new { id = await restaurant.ProvisionAsync(request, ct) });
    [HttpPut]
    public async Task<IActionResult> Update(UpdateRestaurantRequest request, CancellationToken ct)
    {
        await restaurant.UpdateAsync(request, ct);
        return NoContent();
    }
    [HttpGet("settings")]
    public Task<RestaurantSettingsDto> Settings(CancellationToken ct) => restaurant.SettingsAsync(ct);
    [HttpPut("settings")]
    public async Task<IActionResult> Settings(RestaurantSettingsDto request, CancellationToken ct)
    {
        await restaurant.UpdateSettingsAsync(request, ct);
        return NoContent();
    }
    [HttpPatch("order-acceptance")]
    public async Task<IActionResult> Acceptance(OrderAcceptanceRequest request, CancellationToken ct)
    {
        await restaurant.AcceptanceAsync(request, ct);
        return NoContent();
    }
    [HttpGet("opening-hours")]
    public Task<WeeklyInterval[]> Weekly(CancellationToken ct) => restaurant.WeeklyAsync(ct);
    [HttpPut("opening-hours")]
    public async Task<IActionResult> Weekly(WeeklyRequest request, CancellationToken ct)
    {
        await restaurant.WeeklyAsync(request, ct);
        return NoContent();
    }
    [HttpGet("special-hours")]
    public Task<SpecialHourDto[]> Special(DateOnly? from, DateOnly? to, CancellationToken ct) => restaurant.SpecialAsync(from, to, ct);
    [HttpPost("special-hours")]
    public async Task<IActionResult> AddSpecial(SpecialInterval request, CancellationToken ct)
    {
        var id = await restaurant.SpecialAsync(null, request, ct);
        return Created($"{Request.Path}/{id}", new { id });
    }
    [HttpPut("special-hours/{id:guid}")]
    public async Task<IActionResult> UpdateSpecial(Guid id, SpecialInterval request, CancellationToken ct)
    {
        await restaurant.SpecialAsync(id, request, ct);
        return NoContent();
    }
    [HttpDelete("special-hours/{id:guid}")]
    public async Task<IActionResult> DeleteSpecial(Guid id, CancellationToken ct)
    {
        await restaurant.SpecialAsync(id, null, ct);
        return NoContent();
    }
}