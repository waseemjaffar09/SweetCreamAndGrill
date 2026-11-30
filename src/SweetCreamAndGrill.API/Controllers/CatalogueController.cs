using System.ComponentModel.DataAnnotations;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SweetCreamAndGrill.Application.Features.Menus;
using SweetCreamAndGrill.Domain.Enums;

namespace SweetCreamAndGrill.API.Controllers;

[ApiController, ApiVersion("1.0"), AllowAnonymous, Route("api/v{version:apiVersion}")]
public sealed class CatalogueController(IPublicCatalogue catalogue, ICatalogueService admin) : ControllerBase
{
    [HttpGet("menus")] public Task<PublicMenu> Menus(CancellationToken ct,DateTimeOffset? requested=null,OrderType method=OrderType.Collection) => catalogue.Menu(null,ct,requested,requested.HasValue?method:null);
    [HttpGet("menus/{id:guid}")] public Task<PublicMenu> Menu(Guid id,CancellationToken ct) => catalogue.Menu(id,ct);
    [HttpGet("products/{id:guid}")] public Task<ProductDetails> Product(Guid id,CancellationToken ct,DateTimeOffset? requested=null,OrderType method=OrderType.Collection) => catalogue.Details(id,ct,requested,requested.HasValue?method:null);
    [HttpGet("products/featured")] public Task<Summary[]> Featured([Range(1,100)] int? limit,CancellationToken ct) => catalogue.Featured(limit,ct);
    [HttpGet("categories/{id:guid}/products")] public Task<Page<Summary>> Categories(Guid id,CancellationToken ct,[Range(1,1000000)] int page=1,[Range(1,100)] int pageSize=25) => catalogue.Search(null,id,page,pageSize,ct);
    [HttpGet("products/search")] public Task<Page<Summary>> Search([Required,MaxLength(120)] string q,CancellationToken ct,[Range(1,1000000)] int page=1,[Range(1,100)] int pageSize=25,DateTimeOffset? requested=null,OrderType method=OrderType.Collection) => catalogue.Search(q,null,page,pageSize,ct,requested,requested.HasValue?method:null);
    [HttpGet("allergens")] public Task<AllergenDto[]> Allergens(CancellationToken ct) => admin.Allergens(true,ct);
}