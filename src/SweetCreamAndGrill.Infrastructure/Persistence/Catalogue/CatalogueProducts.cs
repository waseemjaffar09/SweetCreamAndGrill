using Microsoft.EntityFrameworkCore;
using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Application.Features.Menus;
using SweetCreamAndGrill.Domain.Entities.Menus;
using SweetCreamAndGrill.Domain.Entities.Allergens;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Catalogue;

internal sealed partial class CatalogueService
{
    public async Task<Page<AdminProduct>> Products(ProductFilter f, Guid? id, CancellationToken ct)
    {
        var r = await Location(ct);
        var cats = C(r).Where(c => f.MenuId == null || c.MenuId == f.MenuId).Select(c => c.Id);
        var q = db.Products.AsNoTracking().Where(p => cats.Contains(p.CategoryId) && (id == null ? p.IsArchived == f.IsArchived : p.Id == id) && (f.CategoryId == null || p.CategoryId == f.CategoryId) && (f.IsActive == null || p.IsActive == f.IsActive) && (f.IsAvailable == null || p.IsAvailable == f.IsAvailable) && (f.IsFeatured == null || p.IsFeatured == f.IsFeatured));
        if (f.Search?.Trim() is { Length: > 0 } term) q = q.Where(p => p.Name.Contains(term) || (p.Description != null && p.Description.Contains(term)));
        var count = await q.CountAsync(ct);
        var ordered = f.Sort.ToLowerInvariant() switch
        {
            "name" => f.Descending ? q.OrderByDescending(p => p.Name) : q.OrderBy(p => p.Name),
            "baseprice" => f.Descending ? q.OrderByDescending(p => p.BasePrice) : q.OrderBy(p => p.BasePrice),
            "createdatutc" => f.Descending ? q.OrderByDescending(p => p.CreatedAtUtc) : q.OrderBy(p => p.CreatedAtUtc),
            "updatedatutc" => f.Descending ? q.OrderByDescending(p => p.UpdatedAtUtc) : q.OrderBy(p => p.UpdatedAtUtc),
            "displayorder" => f.Descending ? q.OrderByDescending(p => p.DisplayOrder) : q.OrderBy(p => p.DisplayOrder),
            _ => throw CatalogueRules.Invalid("sort","Unsupported sort field.")
        };
        var items = await ordered.ThenBy(p => p.Id).Skip((f.Page-1)*f.PageSize).Take(f.PageSize).Select(p => new AdminProduct(p.Id,p.CategoryId,p.Name,p.Slug,p.Description,p.BasePrice,p.DisplayOrder,p.IsActive,p.IsAvailable,p.IsFeatured,p.IsArchived,p.CreatedAtUtc,p.UpdatedAtUtc,EF.Property<byte[]>(p,"RowVersion"))).ToArrayAsync(ct);
        return new(items,f.Page,f.PageSize,count);
    }
    public Task<Guid> Product(Guid? id, ProductInput x, string? version, CancellationToken ct) => Write("ProductDetailsAndPriceSaved",async r =>
    {
        CatalogueRules.Price(x.BasePrice);
        if (!await C(r).AnyAsync(c => c.Id == x.CategoryId,ct)) throw new NotFoundException("Category",x.CategoryId);
        var now = clock.GetUtcNow();
        if (id == null) { var added = new Product(x.CategoryId,x.Name,x.Slug,x.BasePrice,now,x.Description,x.DisplayOrder); db.Products.Add(added); return added.Id; }
        var p = await Parent(r,id.Value,ct,true); Version(p,version);
        p.MoveToCategory(x.CategoryId,now); p.UpdatePrice(x.BasePrice,now); p.UpdateDetails(x.Name,x.Slug,x.Description,x.DisplayOrder,now);
        return p.Id;
    },ct);
    public Task ProductFlag(Guid id, ProductChange change, bool value, CancellationToken ct) => Write($"Product{change}Changed",async r =>
    {
        var p = await Parent(r,id,ct); var now = clock.GetUtcNow();
        switch (change)
        {
            case ProductChange.Archive: p.Archive(now); break;
            case ProductChange.Active: if (value) p.Activate(now); else p.Deactivate(now); break;
            case ProductChange.Available: if (value) p.MarkAvailable(now); else p.MarkUnavailable(now); break;
            case ProductChange.Featured: p.SetFeatured(value,now); break;
        }
        return id;
    },ct);
    public async Task<VariantDto[]> Variants(Guid product, CancellationToken ct)
    {
        await Parent(await Location(ct),product,ct);
        return await db.ProductVariants.AsNoTracking().Where(v => v.ProductId == product).OrderBy(v => v.DisplayOrder).ThenBy(v => v.Id).Select(v => new VariantDto(v.Id,v.Name,v.Description,v.Price,v.Sku,v.DisplayOrder,v.IsDefault,v.IsActive,v.IsAvailable,EF.Property<byte[]>(v,"RowVersion"))).ToArrayAsync(ct);
    }
    public Task<Guid> Variant(Guid product, Guid? id, VariantInput x, string? version, CancellationToken ct) => Write("VariantSaved",async r =>
    {
        await Parent(r,product,ct,true); CatalogueRules.Price(x.Price);
        if (x.IsDefault && !x.IsActive) throw CatalogueRules.Invalid("isDefault","Default variants must be active.");
        var q = db.ProductVariants.Where(v => v.ProductId == product);
        var v = id == null ? new ProductVariant(product,x.Name,x.Price) : await q.SingleOrDefaultAsync(v => v.Id == id,ct) ?? throw new NotFoundException("Variant",id);
        if (id == null) db.ProductVariants.Add(v); else Version(v,version);
        if (x.IsDefault) foreach (var old in await q.Where(other => other.IsDefault && other.Id != v.Id).ToListAsync(ct)) old.SetDefault(false);
        v.UpdateDetails(x.Name,x.Description,x.Sku,x.DisplayOrder); v.UpdatePrice(x.Price); v.SetDefault(x.IsDefault);
        if (x.IsActive) v.Activate(); else v.Deactivate(); if (x.IsAvailable) v.MarkAvailable(); else v.MarkUnavailable();
        return v.Id;
    },ct);
    public Task VariantFlag(Guid product, Guid id, bool? available, CancellationToken ct) => Write("VariantAvailabilityOrRetirement",async r =>
    {
        await Parent(r,product,ct,true);
        var v = await db.ProductVariants.SingleOrDefaultAsync(v => v.Id == id && v.ProductId == product,ct) ?? throw new NotFoundException("Variant",id);
        if (available == null) { v.SetDefault(false); v.Deactivate(); } else if (available.Value) v.MarkAvailable(); else v.MarkUnavailable();
        return id;
    },ct);
    public async Task<ImageDto[]> Images(Guid product, CancellationToken ct)
    {
        await Parent(await Location(ct),product,ct);
        return await db.ProductImages.AsNoTracking().Where(v => v.ProductId == product).OrderBy(v => v.DisplayOrder).ThenBy(v => v.Id).Select(v => new ImageDto(v.Id,v.ImageUrl,v.AltText,v.DisplayOrder,v.IsPrimary,v.IsActive)).ToArrayAsync(ct);
    }
    public Task<Guid> Image(Guid product, Guid? id, ImageInput? x, CancellationToken ct) => x == null ? ChangeImage(new(Application.Features.Images.ImageUse.Product,product,id),null,null,null,null,ct) : Write("ProductImageChanged",async r =>
    {
        await Parent(r,product,ct,true);
        var q = db.ProductImages.Where(v => v.ProductId == product);
        var v = id == null ? new ProductImage(product,x!.ImageUrl) : await q.SingleOrDefaultAsync(v => v.Id == id,ct) ?? throw new NotFoundException("Product image",id);
        if (id == null) db.ProductImages.Add(v);
        if (x == null) { v.SetPrimary(false); v.Deactivate(); return v.Id; }
        CatalogueRules.Image(x.ImageUrl,Hosts);
        if (imageStore.Owns(x.ImageUrl) && (id == null || v.ImageUrl != x.ImageUrl)) throw CatalogueRules.Invalid("imageUrl","Use the managed upload operation.");
        if (x.IsPrimary && !x.IsActive) throw CatalogueRules.Invalid("isPrimary","Primary images must be active.");
        if (x.IsPrimary) foreach (var old in await q.Where(o => o.IsPrimary && o.Id != v.Id).ToListAsync(ct)) old.SetPrimary(false);
        v.UpdateDetails(x.ImageUrl,x.AltText,x.DisplayOrder); v.SetPrimary(x.IsPrimary); if (x.IsActive) v.Activate(); else v.Deactivate();
        return v.Id;
    },ct);
    public Task<AllergenDto[]> Allergens(bool activeOnly, CancellationToken ct) => db.Allergens.AsNoTracking().Where(a => !activeOnly || a.IsActive).OrderBy(a => a.Name).ThenBy(a => a.Id).Select(a => new AllergenDto(a.Id,a.Name,a.Code,a.Description,a.IsActive)).ToArrayAsync(ct);
    public Task<Guid> Allergen(Guid? id, AllergenInput x, CancellationToken ct) => Write("AllergenSaved",async r =>
    {
        var a = id == null ? new Allergen(x.Name,x.Code,x.Description) : await db.Allergens.SingleOrDefaultAsync(a => a.Id == id,ct) ?? throw new NotFoundException("Allergen",id);
        if (id == null) db.Allergens.Add(a); else a.UpdateDetails(x.Name,x.Code,x.Description);
        if (x.IsActive) a.Activate(); else a.Deactivate(); return a.Id;
    },ct);
    internal static Task<WarningDto[]> Declared(ApplicationDbContext db, Guid product, CancellationToken ct) => (from w in db.ProductAllergens.AsNoTracking() join a in db.Allergens on w.AllergenId equals a.Id where w.ProductId == product orderby a.Name,a.Id select new WarningDto(a.Id,a.Name,a.Code,w.MayContain)).ToArrayAsync(ct);
    public async Task<WarningDto[]> Warnings(Guid product, CancellationToken ct) { await Parent(await Location(ct),product,ct); return await Declared(db,product,ct); }
    public Task Assign(Guid product, Assignment[] items, CancellationToken ct) => Write("AllergenAssignmentsReplaced",async r =>
    {
        await Parent(r,product,ct,true);
        if (items.Any(a => a == null) || items.Select(a => a.AllergenId).Distinct().Count() != items.Length) throw CatalogueRules.Invalid("allergens","Assignments must be unique.");
        var ids = items.Select(a => a.AllergenId).ToArray();
        var old = await db.ProductAllergens.Where(a => a.ProductId == product).ToDictionaryAsync(a => a.AllergenId,ct);
        var existing = old.Keys.ToArray();
        if (await db.Allergens.CountAsync(a => ids.Contains(a.Id) && (a.IsActive || existing.Contains(a.Id)),ct) != ids.Length) throw CatalogueRules.Invalid("allergens","Unknown or inactive allergen.");
        foreach (var a in items) { if (old.Remove(a.AllergenId,out var w)) w.SetMayContain(a.MayContain); else db.ProductAllergens.Add(new ProductAllergen(product,a.AllergenId,a.MayContain)); }
        db.ProductAllergens.RemoveRange(old.Values); return product;
    },ct);
}