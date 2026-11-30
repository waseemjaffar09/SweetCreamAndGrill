using System.ComponentModel.DataAnnotations;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Domain.Exceptions;
using ApplicationValidation = SweetCreamAndGrill.Application.Common.Exceptions.ValidationException;

namespace SweetCreamAndGrill.IntegrationTests.Api;

[Microsoft.AspNetCore.Authorization.AllowAnonymous, ApiController, ApiVersion("1.0"), Route("api/v{version:apiVersion}/probe")]
public sealed class ProbeController : ControllerBase
{
    [HttpGet("{failure}")]
    public IActionResult Get(string failure) => throw (failure switch
    {
        "domain" => new DomainException("Invalid state"),
        "missing" => new NotFoundException("Probe", 1),
        "conflict" => new ConflictException("Already exists"),
        "validation" => new ApplicationValidation(new Dictionary<string, string[]> { ["name"] = ["Required"] }),
        _ => (Exception)new InvalidOperationException("internal-test-marker")
    });

    [HttpPost]
    public IActionResult Post(ProbeInput input) => NoContent();
}

public sealed record ProbeInput([Required] string? Name);
