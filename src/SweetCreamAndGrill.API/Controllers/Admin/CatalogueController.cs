using System.ComponentModel.DataAnnotations;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Application.Features.Authentication;
using SweetCreamAndGrill.Application.Features.Menus;
using StatusInput = SweetCreamAndGrill.Application.Features.Menus.StatusRequest;

namespace SweetCreamAndGrill.API.Controllers.Admin;

[ApiController, ApiVersion("1.0"), Authorize(Policy = Permissions.ManageMenu), Route("api/v{version:apiVersion}/admin")]
public sealed class CatalogueController(ICatalogueService service) : ControllerBase
{
    private IActionResult CreatedResource(Guid id) => Created($"{Request.Path}/{id}",new { id });
    private async Task<IActionResult> Done(Task operation) { await operation; return NoContent(); }
    private string? Revision => Request.Headers.IfMatch.FirstOrDefault();
    [HttpGet("menus")] public Task<MenuDto[]> Menus(CancellationToken ct) => service.Menus(null,ct);
    [HttpGet("menus/{id:guid}")] public async Task<MenuDto> Menu(Guid id,CancellationToken ct) => (await service.Menus(id,ct)).SingleOrDefault() ?? throw new NotFoundException("Menu",id);
    [HttpPost("menus")] public async Task<IActionResult> AddMenu(MenuInput x,CancellationToken ct) => CreatedResource(await service.Menu(null,x,null,ct));
    [HttpPut("menus/{id:guid}")] public Task<IActionResult> EditMenu(Guid id,MenuInput x,DateTimeOffset revision,CancellationToken ct) => Done(service.Menu(id,x,revision,ct));
    [HttpPatch("menus/{id:guid}/status")] public Task<IActionResult> MenuStatus(Guid id,StatusInput x,CancellationToken ct) => Done(service.Status(CatalogueKind.Menu,id,x.IsActive,ct));
    [HttpPut("menus/reorder")] public Task<IActionResult> OrderMenus(ReorderRequest x,CancellationToken ct) => Done(service.Reorder(CatalogueKind.Menu,null,x,ct));
    [HttpGet("categories")] public Task<CategoryDto[]> Categories(Guid? menuId,CancellationToken ct) => service.Categories(menuId,null,ct);
    [HttpGet("categories/{id:guid}")] public async Task<CategoryDto> Category(Guid id,CancellationToken ct) => (await service.Categories(null,id,ct)).SingleOrDefault() ?? throw new NotFoundException("Category",id);
    [HttpPost("categories")] public async Task<IActionResult> AddCategory(CategoryInput x,CancellationToken ct) => CreatedResource(await service.Category(null,x,null,ct));
    [HttpPut("categories/{id:guid}")] public Task<IActionResult> EditCategory(Guid id,CategoryInput x,DateTimeOffset revision,CancellationToken ct) => Done(service.Category(id,x,revision,ct));
    [HttpPatch("categories/{id:guid}/status")] public Task<IActionResult> CategoryStatus(Guid id,StatusInput x,CancellationToken ct) => Done(service.Status(CatalogueKind.Category,id,x.IsActive,ct));
    [HttpPut("categories/reorder")] public Task<IActionResult> OrderCategories(ReorderRequest x,CancellationToken ct) => Done(service.Reorder(CatalogueKind.Category,null,x,ct));
    [HttpGet("products")] public Task<Page<AdminProduct>> Products([FromQuery] ProductFilter filter,CancellationToken ct) => service.Products(filter,null,ct);
    [HttpGet("products/{id:guid}")] public async Task<AdminProduct> Product(Guid id,CancellationToken ct) => (await service.Products(new(),id,ct)).Items.SingleOrDefault() ?? throw new NotFoundException("Product",id);
    [HttpPost("products")] public async Task<IActionResult> AddProduct(ProductInput x,CancellationToken ct) => CreatedResource(await service.Product(null,x,null,ct));
    [HttpPut("products/{id:guid}")] public Task<IActionResult> EditProduct(Guid id,ProductInput x,CancellationToken ct) => Done(service.Product(id,x,Revision,ct));
    [HttpPatch("products/{id:guid}/featured")] public Task<IActionResult> Featured(Guid id,FeaturedRequest x,CancellationToken ct) => Done(service.ProductFlag(id,ProductChange.Featured,x.IsFeatured,ct));
    [HttpPatch("products/{id:guid}/status")] public Task<IActionResult> ProductStatus(Guid id,StatusInput x,CancellationToken ct) => Done(service.ProductFlag(id,ProductChange.Active,x.IsActive,ct));
    [HttpDelete("products/{id:guid}")] public Task<IActionResult> Archive(Guid id,CancellationToken ct) => Done(service.ProductFlag(id,ProductChange.Archive,true,ct));
    [HttpPut("products/reorder")] public Task<IActionResult> OrderProducts(ReorderRequest x,CancellationToken ct) => Done(service.Reorder(CatalogueKind.Product,null,x,ct));
    [HttpGet("products/{productId:guid}/variants")] public Task<VariantDto[]> Variants(Guid productId,CancellationToken ct) => service.Variants(productId,ct);
    [HttpGet("products/{productId:guid}/variants/{id:guid}")] public async Task<VariantDto> Variant(Guid productId,Guid id,CancellationToken ct) => (await service.Variants(productId,ct)).SingleOrDefault(v => v.Id == id) ?? throw new NotFoundException("Variant",id);
    [HttpPost("products/{productId:guid}/variants")] public async Task<IActionResult> AddVariant(Guid productId,VariantInput x,CancellationToken ct) => CreatedResource(await service.Variant(productId,null,x,null,ct));
    [HttpPut("products/{productId:guid}/variants/{id:guid}")] public Task<IActionResult> EditVariant(Guid productId,Guid id,VariantInput x,CancellationToken ct) => Done(service.Variant(productId,id,x,Revision,ct));
    [HttpDelete("products/{productId:guid}/variants/{id:guid}")] public Task<IActionResult> Retire(Guid productId,Guid id,CancellationToken ct) => Done(service.VariantFlag(productId,id,null,ct));
    [HttpPut("products/{productId:guid}/variants/reorder")] public Task<IActionResult> OrderVariants(Guid productId,ReorderRequest x,CancellationToken ct) => Done(service.Reorder(CatalogueKind.Variant,productId,x,ct));
    [HttpGet("products/{productId:guid}/images")] public Task<ImageDto[]> Images(Guid productId,CancellationToken ct) => service.Images(productId,ct);
    [HttpGet("products/{productId:guid}/images/{id:guid}")] public async Task<ImageDto> Image(Guid productId,Guid id,CancellationToken ct) => (await service.Images(productId,ct)).SingleOrDefault(i => i.Id == id) ?? throw new NotFoundException("Image",id);
    [HttpPost("products/{productId:guid}/images")] public async Task<IActionResult> AddImage(Guid productId,ImageInput x,CancellationToken ct) => CreatedResource(await service.Image(productId,null,x,ct));
    [HttpPut("products/{productId:guid}/images/{id:guid}")] public Task<IActionResult> EditImage(Guid productId,Guid id,ImageInput x,CancellationToken ct) => Done(service.Image(productId,id,x,ct));
    [HttpDelete("products/{productId:guid}/images/{id:guid}")] public Task<IActionResult> HideImage(Guid productId,Guid id,CancellationToken ct) => Done(service.Image(productId,id,null,ct));
    [HttpPut("products/{productId:guid}/images/reorder")] public Task<IActionResult> OrderImages(Guid productId,ReorderRequest x,CancellationToken ct) => Done(service.Reorder(CatalogueKind.Image,productId,x,ct));
    [HttpGet("allergens")] public Task<AllergenDto[]> Allergens(CancellationToken ct) => service.Allergens(false,ct);
    [HttpGet("allergens/{id:guid}")] public async Task<AllergenDto> Allergen(Guid id,CancellationToken ct) => (await service.Allergens(false,ct)).SingleOrDefault(a => a.Id == id) ?? throw new NotFoundException("Allergen",id);
    [HttpPost("allergens")] public async Task<IActionResult> AddAllergen(AllergenInput x,CancellationToken ct) => CreatedResource(await service.Allergen(null,x,ct));
    [HttpPut("allergens/{id:guid}")] public Task<IActionResult> EditAllergen(Guid id,AllergenInput x,CancellationToken ct) => Done(service.Allergen(id,x,ct));
    [HttpGet("products/{productId:guid}/allergens")] public Task<WarningDto[]> Warnings(Guid productId,CancellationToken ct) => service.Warnings(productId,ct);
    [HttpPut("products/{productId:guid}/allergens")] public Task<IActionResult> Assign(Guid productId,[FromBody,MaxLength(500)] Assignment[] items,CancellationToken ct) => Done(service.Assign(productId,items,ct));
}

[ApiController, ApiVersion("1.0"), Authorize(Policy = Permissions.ManageProductAvailability), Route("api/v{version:apiVersion}/admin/products")]
public sealed class ProductAvailabilityController(ICatalogueService service) : ControllerBase
{
    [HttpPatch("{id:guid}/availability")] public async Task<IActionResult> Product(Guid id,AvailabilityRequest x,CancellationToken ct) { await service.ProductFlag(id,ProductChange.Available,x.IsAvailable,ct); return NoContent(); }
    [HttpPatch("{productId:guid}/variants/{id:guid}/availability")] public async Task<IActionResult> Variant(Guid productId,Guid id,AvailabilityRequest x,CancellationToken ct) { await service.VariantFlag(productId,id,x.IsAvailable,ct); return NoContent(); }
}