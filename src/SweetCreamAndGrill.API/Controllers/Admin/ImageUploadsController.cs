using System.ComponentModel.DataAnnotations;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SweetCreamAndGrill.Application.Features.Authentication;
using SweetCreamAndGrill.Application.Features.Images;

namespace SweetCreamAndGrill.API.Controllers.Admin;

public sealed class ImageForm
{
    [Required] public required IFormFile File { get; init; }
    [MaxLength(500)] public string? AltText { get; init; }
    [Range(0,int.MaxValue)] public int? DisplayOrder { get; init; }
    public bool? IsPrimary { get; init; }
}

[ApiController, ApiVersion("1.0"), Route("api/v{version:apiVersion}/admin")]
public sealed class ImageUploadsController(IImageManagementService images) : ControllerBase
{
    private async Task<UploadedImage> Upload(ImageTarget target,ImageForm form,CancellationToken ct)
    {
        using var stream = form.File.OpenReadStream();
        return await images.UploadAsync(target,stream,Path.GetExtension(form.File.FileName),form.AltText,form.DisplayOrder,form.IsPrimary,ct);
    }
    [Authorize(Policy=Permissions.ManageMenu),HttpPost("products/{productId:guid}/images/upload"),Consumes("multipart/form-data")]
    public Task<UploadedImage> Product(Guid productId,[FromForm] ImageForm form,CancellationToken ct) => Upload(new(ImageUse.Product,productId),form,ct);
    [Authorize(Policy=Permissions.ManageMenu),HttpPut("products/{productId:guid}/images/{imageId:guid}/upload"),Consumes("multipart/form-data")]
    public Task<UploadedImage> Replace(Guid productId,Guid imageId,[FromForm] ImageForm form,CancellationToken ct) => Upload(new(ImageUse.Product,productId,imageId),form,ct);
    [Authorize(Policy=Permissions.ManageMenu),HttpPost("categories/{categoryId:guid}/image"),Consumes("multipart/form-data")]
    public Task<UploadedImage> Category(Guid categoryId,[FromForm] ImageForm form,CancellationToken ct) => Upload(new(ImageUse.Category,categoryId),form,ct);
    [Authorize(Policy=Permissions.ManageMenu),HttpDelete("categories/{categoryId:guid}/image")]
    public async Task<IActionResult> RemoveCategory(Guid categoryId,CancellationToken ct) { await images.RemoveAsync(new(ImageUse.Category,categoryId),ct); return NoContent(); }
    [Authorize(Policy=Permissions.ManageRestaurant),HttpPost("restaurant/logo"),Consumes("multipart/form-data")]
    public Task<UploadedImage> Logo([FromForm] ImageForm form,CancellationToken ct) => Upload(new(ImageUse.Logo),form,ct);
    [Authorize(Policy=Permissions.ManageRestaurant),HttpPost("restaurant/banner"),Consumes("multipart/form-data")]
    public Task<UploadedImage> Banner([FromForm] ImageForm form,CancellationToken ct) => Upload(new(ImageUse.Banner),form,ct);
    [Authorize(Policy=Permissions.ManageRestaurant),HttpDelete("restaurant/logo")]
    public async Task<IActionResult> RemoveLogo(CancellationToken ct) { await images.RemoveAsync(new(ImageUse.Logo),ct); return NoContent(); }
    [Authorize(Policy=Permissions.ManageRestaurant),HttpDelete("restaurant/banner")]
    public async Task<IActionResult> RemoveBanner(CancellationToken ct) { await images.RemoveAsync(new(ImageUse.Banner),ct); return NoContent(); }
}