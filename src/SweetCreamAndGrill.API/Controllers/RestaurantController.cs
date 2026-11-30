using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SweetCreamAndGrill.Application.Features.Restaurant.DTOs;
using SweetCreamAndGrill.Application.Features.Restaurant.Services;

namespace SweetCreamAndGrill.API.Controllers;

[ApiController, ApiVersion("1.0"), AllowAnonymous, Route("api/v{version:apiVersion}/restaurant")]
public sealed class RestaurantController(RestaurantService restaurant, RestaurantAvailabilityService availability) : ControllerBase
{
    [HttpGet]
    public Task<RestaurantResponse> Get(CancellationToken ct) => restaurant.InfoAsync(ct);
    [HttpGet("opening-hours")]
    public Task<ScheduleDto> Hours(CancellationToken ct) => restaurant.PublicHoursAsync(ct);
    [HttpGet("availability")]
    public Task<AvailabilityDto> Availability(CancellationToken ct) => availability.NowAsync(ct);
}