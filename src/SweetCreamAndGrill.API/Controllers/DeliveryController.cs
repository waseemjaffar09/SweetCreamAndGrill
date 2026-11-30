using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SweetCreamAndGrill.Application.Features.Delivery;

namespace SweetCreamAndGrill.API.Controllers;

[ApiController,ApiVersion("1.0"),Route("api/v{version:apiVersion}/delivery"),AllowAnonymous,EnableRateLimiting("auth")]
public sealed class DeliveryController(DeliveryEligibilityService service) : ControllerBase
{
    [HttpPost("check-postcode")]
    public Task<CoverageResponse> Check(PostcodeRequest input,CancellationToken ct) => service.CheckAsync(input.Postcode,ct);
}