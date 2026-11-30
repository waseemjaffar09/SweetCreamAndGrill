using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Application.Features.Menus;
using SweetCreamAndGrill.Application.Features.Modifiers;
using SweetCreamAndGrill.Application.Features.Restaurant.Services;
using SweetCreamAndGrill.Domain.Entities.Menus;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Catalogue;

internal sealed partial class PublicCatalogue(ApplicationDbContext db, IRestaurantRepository restaurant, IConfiguration config, RestaurantAvailabilityService restaurantAvailability, Application.Features.Images.IImageStorageService imagesStore) : IPublicCatalogue, ICatalogueAvailabilityService, Application.Features.Cart.ICartCatalogue
{
    private sealed record Root(Guid Id,string Name,string Slug,string? Description,int DisplayOrder);
    private sealed record Branch(Guid Id,Guid MenuId,Guid? Parent,string Name,string Slug,string? Description,string? Image,int Order);
    private sealed record Scope(Guid Location,string Currency,Root[] Menus,Branch[] Categories);
    private async Task<Scope> Load(Guid? menu,CancellationToken ct)
    {
        var state = await restaurant.StateAsync(false,ct);
        var menus = await db.Menus.AsNoTracking().Where(m => state.Location.IsActive && m.IsActive && m.RestaurantId == state.Location.Id && (menu == null || m.Id == menu)).OrderBy(m => m.DisplayOrder).ThenBy(m => m.Id).Select(m => new Root(m.Id,m.Name,m.Slug,m.Description,m.DisplayOrder)).ToArrayAsync(ct);
        if (menu != null && menus.Length == 0) throw new NotFoundException("Menu",menu);
        var ids = menus.Select(m => m.Id).ToArray();
        var cats = await db.Categories.AsNoTracking().Where(c => c.IsActive && ids.Contains(c.MenuId)).OrderBy(c => c.DisplayOrder).ThenBy(c => c.Id).Select(c => new Branch(c.Id,c.MenuId,c.ParentCategoryId,c.Name,c.Slug,c.Description,c.ImageUrl,c.DisplayOrder)).ToArrayAsync(ct);
        var map = cats.ToDictionary(c => c.Id);
        bool Visible(Branch c)
        {
            var seen = new HashSet<Guid>();
            while (c.Parent is Guid p) { if (!seen.Add(p) || !map.TryGetValue(p,out var parent) || parent.MenuId != c.MenuId) return false; c = parent; }
            return true;
        }
        return new(state.Location.Id,state.Settings.CurrencyCode,menus,cats.Where(Visible).ToArray());
    }
    private IQueryable<Product> Products(Scope scope)
    {
        var ids = scope.Categories.Select(c => c.Id).ToArray();
        return db.Products.AsNoTracking().Where(p => p.IsActive && !p.IsArchived && ids.Contains(p.CategoryId));
    }
    private IQueryable<Summary> Summaries(IQueryable<Product> products,string currency,Guid location) =>
        from p in products
        let has = db.ProductVariants.Any(v => v.ProductId == p.Id && v.IsActive)
        let blocked = (from a in db.ProductModifierGroups join g in db.ModifierGroups on a.ModifierGroupId equals g.Id where a.ProductId == p.Id && a.IsActive && g.IsActive && g.RestaurantId == location && (a.MinimumSelectionsOverride ?? g.MinimumSelections) > db.ModifierOptions.Count(o => o.ModifierGroupId == g.Id && o.IsActive && o.IsAvailable) select a.Id).Any()
        let min = db.ProductVariants.Where(v => v.ProductId == p.Id && v.IsActive && v.IsAvailable).Min(v => (decimal?)v.Price)
        let max = db.ProductVariants.Where(v => v.ProductId == p.Id && v.IsActive && v.IsAvailable).Max(v => (decimal?)v.Price)
        from image in db.ProductImages.Where(i => i.ProductId == p.Id && i.IsActive).OrderByDescending(i => i.IsPrimary).ThenBy(i => i.DisplayOrder).ThenBy(i => i.Id).Take(1).DefaultIfEmpty()
        select new Summary(p.Id,p.CategoryId,p.Name,p.Slug,p.Description,image == null ? null : image.ImageUrl,image == null ? null : image.AltText,p.BasePrice,has ? min : p.BasePrice,has ? max : p.BasePrice,has,p.IsAvailable,p.IsAvailable && (!has || min != null) && !blocked,p.IsFeatured,p.DisplayOrder,currency);

    public async Task<PublicMenu> Menu(Guid? id,CancellationToken ct,DateTimeOffset? requested=null,Domain.Enums.OrderType? method=null)
    {
        var scope = await Load(id,ct);
        var items = await Summaries(Products(scope).OrderBy(p => p.DisplayOrder).ThenBy(p => p.Id),scope.Currency,scope.Location).ToArrayAsync(ct);
        await ApplyAvailability(scope,items,requested,method,ct);
        var byCategory = items.ToLookup(p => p.CategoryId);
        var children = scope.Categories.ToLookup(c => c.Parent);
        CategoryNode Node(Branch c) => new(c.Id,c.Name,c.Slug,c.Description,c.Image,c.Order,children[c.Id].Select(Node).ToArray(),byCategory[c.Id].ToArray());
        return new(scope.Location,scope.Currency,scope.Menus.Select(m => new MenuNode(m.Id,m.Name,m.Slug,m.Description,m.DisplayOrder,children[null].Where(c => c.MenuId == m.Id).Select(Node).ToArray())).ToArray());
    }
    public async Task<Page<Summary>> Search(string? term,Guid? category,int page,int size,CancellationToken ct,DateTimeOffset? requested=null,Domain.Enums.OrderType? method=null)
    {
        var scope = await Load(null,ct);
        if (category != null && !scope.Categories.Any(c => c.Id == category)) throw new NotFoundException("Category",category);
        var q = Products(scope).Where(p => category == null || p.CategoryId == category);
        term = term?.Trim();
        if (category == null && string.IsNullOrEmpty(term)) throw CatalogueRules.Invalid("q","Supply a search term.");
        if (!string.IsNullOrEmpty(term))
        {
            var matches = db.Categories.Where(c => c.Name.Contains(term)).Select(c => c.Id);
            q = q.Where(p => p.Name.Contains(term) || (p.Description != null && p.Description.Contains(term)) || matches.Contains(p.CategoryId));
        }
        var count = await q.CountAsync(ct);
        var slice = q.OrderByDescending(p => term != null && p.Name.Contains(term)).ThenBy(p => p.DisplayOrder).ThenBy(p => p.Id).Skip((page-1)*size).Take(size);
        var items = await Summaries(slice,scope.Currency,scope.Location).ToArrayAsync(ct);
        await ApplyAvailability(scope,items,requested,method,ct);
        return new(items,page,size,count);
    }
    public async Task<Summary[]> Featured(int? limit,CancellationToken ct)
    {
        var scope = await Load(null,ct);
        var max = Math.Clamp(config.GetValue("Catalogue:FeaturedLimit",20),1,100);
        var items = await Summaries(Products(scope).Where(p => p.IsFeatured).OrderBy(p => p.DisplayOrder).ThenBy(p => p.Id).Take(Math.Min(limit ?? max,max)),scope.Currency,scope.Location).ToArrayAsync(ct);
        await ApplyAvailability(scope,items,null,null,ct);
        return items;
    }
    public async Task<ProductDetails> Details(Guid id,CancellationToken ct,DateTimeOffset? requested=null,Domain.Enums.OrderType? method=null)
    {
        var scope = await Load(null,ct);
        var p = await Summaries(Products(scope).Where(p => p.Id == id),scope.Currency,scope.Location).SingleOrDefaultAsync(ct) ?? throw new NotFoundException("Product",id);
        var c = scope.Categories.Single(c => c.Id == p.CategoryId);
        var variants = await db.ProductVariants.AsNoTracking().Where(v => v.ProductId == id && v.IsActive).OrderBy(v => v.DisplayOrder).ThenBy(v => v.Id).Select(v => new PublicVariant(v.Id,v.Name,v.Description,v.Price,v.DisplayOrder,v.IsDefault,v.IsAvailable)).ToArrayAsync(ct);
        var images = await db.ProductImages.AsNoTracking().Where(i => i.ProductId == id && i.IsActive).OrderByDescending(i => i.IsPrimary).ThenBy(i => i.DisplayOrder).ThenBy(i => i.Id).Select(i => new PublicImage(i.Id,i.ImageUrl,i.AltText,i.DisplayOrder,i.IsPrimary)).ToArrayAsync(ct);
        var warnings = await CatalogueService.Declared(db,id,ct);
        var groups = await EffectiveGroups(scope.Location,id,ct);
        Summary[] details = [p];
        await ApplyAvailability(scope,details,requested,method,ct);
        return new(details[0],c.Name,c.MenuId,variants,images,warnings.Length == 0 ? "NotProvidedOrVerified" : "Configured",warnings,groups);
    }

    private async Task<PublicGroup[]> EffectiveGroups(Guid location, Guid product, CancellationToken ct) => (await GroupBatch(location,[product],ct))[product].ToArray();

    private async Task<ILookup<Guid,PublicGroup>> GroupBatch(Guid location, Guid[] products, CancellationToken ct)
    {
        var assignments = await (from a in db.ProductModifierGroups.AsNoTracking() join g in db.ModifierGroups on a.ModifierGroupId equals g.Id where products.Contains(a.ProductId) && a.IsActive && g.IsActive && g.RestaurantId == location orderby a.DisplayOrder,a.Id select new { a.Id,a.ProductId, GroupId = g.Id, g.Name, g.Description, g.SelectionType, Min = a.MinimumSelectionsOverride ?? g.MinimumSelections, Max = a.MaximumSelectionsOverride ?? g.MaximumSelections, a.DisplayOrder }).ToArrayAsync(ct);
        var ids = assignments.Select(a => a.GroupId).ToArray();
        var options = await db.ModifierOptions.AsNoTracking().Where(o => ids.Contains(o.ModifierGroupId) && o.IsActive).OrderBy(o => o.DisplayOrder).ThenBy(o => o.Id).Select(o => new { o.Id,o.ModifierGroupId,o.Name,o.Description,o.AdditionalPrice,o.IsDefault,o.IsAvailable,o.DisplayOrder }).ToArrayAsync(ct);
        var optionIds = options.Select(o => o.Id).ToArray();
        var warnings = await (from w in db.ModifierOptionAllergens.AsNoTracking() join a in db.Allergens on w.AllergenId equals a.Id where optionIds.Contains(w.ModifierOptionId) orderby a.Name,a.Id select new { w.ModifierOptionId, Warning = new WarningDto(a.Id,a.Name,a.Code,w.MayContain) }).ToArrayAsync(ct);
        var byOption = warnings.ToLookup(w => w.ModifierOptionId,w => w.Warning);
        var byGroup = options.ToLookup(o => o.ModifierGroupId,o => new PublicOption(o.Id,o.Name,o.Description,o.AdditionalPrice,o.IsDefault && o.IsAvailable,o.IsAvailable,o.DisplayOrder,byOption[o.Id].ToArray()));
        return assignments.ToLookup(a => a.ProductId,a => new PublicGroup(a.Id,a.GroupId,a.Name,a.Description,a.SelectionType,a.Min,a.Max,a.DisplayOrder,byGroup[a.GroupId].ToArray()));
    }

    public async Task<Dictionary<Guid,ProductDetails>> CartProducts(Guid[] ids,DateTimeOffset? time,Domain.Enums.OrderType? method,CancellationToken ct)
    {
        if (ids.Length == 0) return [];
        var scope = await Load(null,ct);
        var products = await Summaries(Products(scope).Where(p => ids.Contains(p.Id)),scope.Currency,scope.Location).ToArrayAsync(ct);
        await ApplyAvailability(scope,products,time,method,ct);
        var groups = await GroupBatch(scope.Location,ids,ct);
        var variants = (await db.ProductVariants.AsNoTracking().Where(v => v.IsActive && ids.Contains(v.ProductId)).Select(v => new { v.ProductId, Item = new PublicVariant(v.Id,v.Name,v.Description,v.Price,v.DisplayOrder,v.IsDefault,v.IsAvailable) }).ToArrayAsync(ct)).ToLookup(v => v.ProductId,v => v.Item);
        var warnings = (await (from w in db.ProductAllergens.AsNoTracking() join a in db.Allergens on w.AllergenId equals a.Id where ids.Contains(w.ProductId) select new { w.ProductId, Item = new WarningDto(a.Id,a.Name,a.Code,w.MayContain) }).ToArrayAsync(ct)).ToLookup(w => w.ProductId,w => w.Item);
        var cats = scope.Categories.ToDictionary(c => c.Id);
        return products.ToDictionary(p => p.ProductId,p => new ProductDetails(p,cats[p.CategoryId].Name,cats[p.CategoryId].MenuId,variants[p.ProductId].ToArray(),[],warnings.Contains(p.ProductId) ? "Configured" : "NotProvidedOrVerified",warnings[p.ProductId].ToArray(),groups[p.ProductId].ToArray()));
    }
}