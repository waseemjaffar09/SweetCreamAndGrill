using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Application.Features.Images;
using SweetCreamAndGrill.Domain.Entities.Menus;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Catalogue;

internal sealed partial class CatalogueService : IImageManagementService
{
    private async Task Clean(string? reference)
    {
        if (!imageStore.Owns(reference)) return;
        try
        {
            foreach (var url in new[] {reference,imageStore.Thumbnail(reference)}.OfType<string>())
            {
                if (await db.ProductImages.AnyAsync(i => i.ImageUrl == url) || await db.Categories.AnyAsync(c => c.ImageUrl == url) || await db.Restaurants.AnyAsync(r => r.LogoUrl == url || r.BannerImageUrl == url)) return;
                imageStore.Delete(url);
                log.LogInformation("Managed image deleted by {UserId}",actor.UserId);
            }
        }
        catch (Exception) { log.LogWarning("Managed image cleanup deferred for administrator {UserId}",actor.UserId); }
    }
    public Task<UploadedImage> UploadAsync(ImageTarget target, Stream input,string extension,string? altText,int? order,bool? primary,CancellationToken ct) => UploadCore(target,input,extension,altText,order,primary,null,ct);

    internal Task<UploadedImage> UploadDevelopmentImageAsync(ImageTarget target,Stream input,string? alt,Func<Guid,Task> recheck,CancellationToken ct) => UploadCore(target,input,".webp",alt,null,true,recheck,ct);

    private async Task<UploadedImage> UploadCore(ImageTarget target,Stream input,string extension,string? altText,int? order,bool? primary,Func<Guid,Task>? recheck,CancellationToken ct)
    {
        ProcessedImage processed;
        try { processed = await imageProcessor.ProcessAsync(input,extension,target.Use,ct); }
        catch (ValidationException) { log.LogWarning("Invalid {ImageUse} upload by {UserId}",target.Use,actor.UserId); throw; }
        var saved = await imageStore.SaveAsync(processed,ct);
        try { return new(await ChangeImage(target,saved.ImageUrl,altText,order,primary,ct,recheck),saved); }
        catch { await Clean(saved.ImageUrl); throw; }
    }
    public Task RemoveAsync(ImageTarget target,CancellationToken ct) => ChangeImage(target,null,null,null,null,ct);
    private async Task<Guid> ChangeImage(ImageTarget target,string? url,string? alt,int? order,bool? primary,CancellationToken ct,Func<Guid,Task>? recheck=null)
    {
        string? obsolete = null;
        var id = await Write($"{target.Use}ImageChanged",async r =>
        {
            if(recheck!=null) await recheck(r);
            var now = clock.GetUtcNow();
            if (target.Use is ImageUse.Logo or ImageUse.Banner)
            {
                var location = await db.Restaurants.SingleAsync(x => x.Id == r,ct);
                obsolete = target.Use == ImageUse.Logo ? location.LogoUrl : location.BannerImageUrl;
                location.UpdateBranding(target.Use == ImageUse.Logo ? url : location.LogoUrl,target.Use == ImageUse.Banner ? url : location.BannerImageUrl,now);
                return r;
            }
            if (target.Use == ImageUse.Category)
            {
                var category = await C(r).SingleOrDefaultAsync(x => x.Id == target.ParentId,ct) ?? throw new NotFoundException("Category",target.ParentId);
                obsolete = category.ImageUrl;
                category.UpdateDetails(category.Name,category.Slug,category.Description,url,category.DisplayOrder,now);
                return category.Id;
            }
            var product = await Parent(r,target.ParentId!.Value,ct,true);
            var q = db.ProductImages.Where(i => i.ProductId == product.Id);
            var image = target.ImageId == null ? new ProductImage(product.Id,url!) : await q.SingleOrDefaultAsync(i => i.Id == target.ImageId,ct) ?? throw new NotFoundException("Product image",target.ImageId);
            if (target.ImageId.HasValue) obsolete = image.ImageUrl;
            if (url == null) { db.ProductImages.Remove(image); return image.Id; }
            var newPrimary = primary ?? (image.IsPrimary || !await q.AnyAsync(i => i.IsActive && i.IsPrimary,ct));
            if (newPrimary) foreach (var old in await q.Where(i => i.Id != image.Id && i.IsPrimary).ToListAsync(ct)) old.SetPrimary(false);
            if (!target.ImageId.HasValue) db.ProductImages.Add(image);
            image.UpdateDetails(url,alt ?? image.AltText,order ?? image.DisplayOrder); image.Activate(); image.SetPrimary(newPrimary);
            return image.Id;
        },ct);
        await Clean(obsolete);
        return id;
    }
}