using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SweetCreamAndGrill.Application.Features.Modifiers;
using SweetCreamAndGrill.Application.Features.Menus;

namespace SweetCreamAndGrill.API.Controllers;

[ApiController, ApiVersion("1.0"), AllowAnonymous, Route("api/v{version:apiVersion}/products/{id:guid}")]
public sealed class ProductCustomizationController(IPublicCatalogue catalogue, ProductCustomizationValidator validator) : ControllerBase
{
    [HttpGet("modifiers")]
    public async Task<IActionResult> Modifiers(Guid id, CancellationToken ct)
    {
        var product = await catalogue.Details(id,ct);
        return Ok(new { ProductId = id, product.Product.CurrencyCode, product.Product.IsOrderable, product.AvailabilityReason, product.ModifierGroups });
    }

    [HttpPost("validate-customization")]
    public Task<Preview> Validate(Guid id, PreviewRequest request, CancellationToken ct) => validator.ValidateAsync(id,request,ct);
}