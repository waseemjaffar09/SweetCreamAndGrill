using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Application.Features.Authentication;
using SweetCreamAndGrill.Application.Features.Menus;
using SweetCreamAndGrill.Application.Features.Restaurant.Services;
using SweetCreamAndGrill.Domain.Entities.Menus;
using MenuEntity = SweetCreamAndGrill.Domain.Entities.Menus.Menu;
using CategoryEntity = SweetCreamAndGrill.Domain.Entities.Menus.Category;
using ProductEntity = SweetCreamAndGrill.Domain.Entities.Menus.Product;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Catalogue;

internal sealed partial class CatalogueService(ApplicationDbContext db, IRestaurantRepository restaurant, ICurrentUserService actor,
    TimeProvider clock, IConfiguration config, ILogger<CatalogueService> log,
    Application.Features.Images.IImageStorageService imageStore, Application.Features.Images.IImageProcessingService imageProcessor) : ICatalogueService
{
    private async Task<Guid> Location(CancellationToken ct) => (await restaurant.LocationAsync(false,ct)).Id;
    private IQueryable<MenuEntity> M(Guid r) => db.Menus.Where(m => m.RestaurantId == r);
    private IQueryable<CategoryEntity> C(Guid r)
    {
        var ids = M(r).Select(m => m.Id);
        return db.Categories.Where(c => ids.Contains(c.MenuId));
    }
    private IQueryable<ProductEntity> P(Guid r)
    {
        var ids = C(r).Select(c => c.Id);
        return db.Products.Where(p => ids.Contains(p.CategoryId));
    }
    private async Task<ProductEntity> Parent(Guid r, Guid p, CancellationToken ct, bool edit = false)
    {
        var product = await P(r).SingleOrDefaultAsync(x => x.Id == p,ct) ?? throw new NotFoundException("Product",p);
        if (edit && product.IsArchived) throw new ConflictException("Product is archived.");
        return product;
    }
    private async Task<Guid> Write(string operation, Func<Guid,Task<Guid>> action, CancellationToken ct)
    {
        var r = await Location(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT [Id] FROM [restaurant].[Restaurants] WITH (UPDLOCK,HOLDLOCK) WHERE [Id]={r}",ct);
        try
        {
            var id = await action(r);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            log.LogInformation("Catalogue {Operation} on {ResourceId} in restaurant {RestaurantId} by {UserId}",operation,id,r,actor.UserId);
            return id;
        }
        catch (DbUpdateConcurrencyException) { throw new ConflictException("Catalogue data changed; reload before retrying."); }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2601 or 2627 } duplicate && duplicate.Message.Contains("IX_Coupons_Code",StringComparison.Ordinal)) { throw new ConflictException("Coupon code already exists."); }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2601 or 2627 } sql && new[] { "IX_Menus_RestaurantId_Slug", "IX_Categories_MenuId_Slug", "IX_Products_CategoryId_Slug", "IX_Allergens_Code", "IX_ProductAllergens_ProductId_AllergenId", "IX_ModifierOptionAllergens_ModifierOptionId_AllergenId", "IX_ProductModifierGroups_ProductId_ModifierGroupId" }.Any(n => sql.Message.Contains(n,StringComparison.Ordinal))) { throw new ConflictException("This slug, code or assignment already exists."); }
    }
    private string[] Hosts => config.GetSection("Catalogue:ImageHosts").Get<string[]>() ?? [];
    private static void Revision(DateTimeOffset actual, DateTimeOffset? expected)
    {
        if (expected != actual) throw new ConflictException("Supply the current UpdatedAtUtc revision.");
    }
    private void Version<TEntity>(TEntity entity, string? expected) where TEntity : class
    {
        var actual = db.Entry(entity).Property<byte[]>("RowVersion").CurrentValue!;
        if (expected?.Trim('"') != Convert.ToBase64String(actual)) throw new ConflictException("Supply the current rowversion in If-Match.");
    }
    public async Task<MenuDto[]> Menus(Guid? id, CancellationToken ct) => await M(await Location(ct)).AsNoTracking().Where(m => id == null || m.Id == id).OrderBy(m => m.DisplayOrder).ThenBy(m => m.Id).Select(m => new MenuDto(m.Id,m.RestaurantId,m.Name,m.Slug,m.Description,m.DisplayOrder,m.IsActive,m.CreatedAtUtc,m.UpdatedAtUtc)).ToArrayAsync(ct);
    public Task<Guid> Menu(Guid? id, MenuInput x, DateTimeOffset? revision, CancellationToken ct) => Write("MenuSaved",async r =>
    {
        var now = clock.GetUtcNow();
        if (id == null) { var added = new MenuEntity(r,x.Name,x.Slug,now,x.Description,x.DisplayOrder); db.Menus.Add(added); return added.Id; }
        var m = await M(r).SingleOrDefaultAsync(m => m.Id == id,ct) ?? throw new NotFoundException("Menu",id);
        Revision(m.UpdatedAtUtc,revision);
        m.UpdateDetails(x.Name,x.Slug,x.Description,x.DisplayOrder,now);
        return m.Id;
    },ct);
    public async Task<CategoryDto[]> Categories(Guid? menu, Guid? id, CancellationToken ct) => await C(await Location(ct)).AsNoTracking().Where(c => (menu == null || c.MenuId == menu) && (id == null || c.Id == id)).OrderBy(c => c.DisplayOrder).ThenBy(c => c.Id).Select(c => new CategoryDto(c.Id,c.MenuId,c.ParentCategoryId,c.Name,c.Slug,c.Description,c.ImageUrl,c.DisplayOrder,c.IsActive,c.CreatedAtUtc,c.UpdatedAtUtc)).ToArrayAsync(ct);
    public Task<Guid> Category(Guid? id, CategoryInput x, DateTimeOffset? revision, CancellationToken ct) => Write("CategorySaved",async r =>
    {
        CatalogueRules.Image(x.ImageUrl,Hosts);
        if (!await M(r).AnyAsync(m => m.Id == x.MenuId,ct)) throw new NotFoundException("Menu",x.MenuId);
        var parents = await db.Categories.Where(c => c.MenuId == x.MenuId).ToDictionaryAsync(c => c.Id,c => c.ParentCategoryId,ct);
        CatalogueRules.Parent(id,x.ParentCategoryId,parents);
        var now = clock.GetUtcNow();
        if (id == null) { if (imageStore.Owns(x.ImageUrl)) throw CatalogueRules.Invalid("imageUrl","Use the managed upload operation."); var added = new CategoryEntity(x.MenuId,x.Name,x.Slug,now,x.ParentCategoryId,x.Description,x.ImageUrl,x.DisplayOrder); db.Categories.Add(added); return added.Id; }
        var c = await C(r).SingleOrDefaultAsync(c => c.Id == id && c.MenuId == x.MenuId,ct) ?? throw new NotFoundException("Category in menu",id);
        Revision(c.UpdatedAtUtc,revision);
        if (imageStore.Owns(x.ImageUrl) && c.ImageUrl != x.ImageUrl) throw CatalogueRules.Invalid("imageUrl","Use the managed upload operation.");
        c.UpdateDetails(x.Name,x.Slug,x.Description,x.ImageUrl,x.DisplayOrder,now);
        c.MoveToParent(x.ParentCategoryId,now);
        return c.Id;
    },ct);
    public Task Status(CatalogueKind kind, Guid id, bool active, CancellationToken ct) => Write($"{kind}StatusChanged",async r =>
    {
        var now = clock.GetUtcNow();
        if (kind == CatalogueKind.Menu) { var m = await M(r).SingleOrDefaultAsync(x => x.Id == id,ct) ?? throw new NotFoundException("Menu",id); if (active) m.Activate(now); else m.Deactivate(now); }
        else { var c = await C(r).SingleOrDefaultAsync(x => x.Id == id,ct) ?? throw new NotFoundException("Category",id); if (active) c.Activate(now); else c.Deactivate(now); }
        return id;
    },ct);
}