using Microsoft.EntityFrameworkCore;
using SweetCreamAndGrill.Application.Features.Menus;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Catalogue;

internal sealed partial class CatalogueService
{
    public Task Reorder(CatalogueKind kind, Guid? product, ReorderRequest request, CancellationToken ct) => Write($"{kind}Reordered",async r =>
    {
        var items = request.Items;
        if (items.Any(x => x == null || x.DisplayOrder < 0) || items.Select(x => x.Id).Distinct().Count() != items.Length) throw CatalogueRules.Invalid("items","Invalid or duplicate reorder entry.");
        var positions = items.ToDictionary(x => x.Id,x => x.DisplayOrder);
        var ids = positions.Keys.ToArray(); var now = clock.GetUtcNow();
        void Check(int count) { if (count != ids.Length) throw CatalogueRules.Invalid("items","Every entry must belong to this parent."); }
        if (kind == CatalogueKind.Menu)
        {
            var rows = await M(r).Where(x => ids.Contains(x.Id)).ToListAsync(ct); Check(rows.Count);
            foreach (var m in rows) m.UpdateDetails(m.Name,m.Slug,m.Description,positions[m.Id],now);
        }
        else if (kind == CatalogueKind.Category)
        {
            var rows = await C(r).Where(x => ids.Contains(x.Id) && (x.ParentCategoryId ?? x.MenuId) == request.ParentId).ToListAsync(ct); Check(rows.Count);
            foreach (var c in rows) c.UpdateDetails(c.Name,c.Slug,c.Description,c.ImageUrl,positions[c.Id],now);
        }
        else if (kind == CatalogueKind.Product)
        {
            var rows = await P(r).Where(x => ids.Contains(x.Id) && x.CategoryId == request.ParentId).ToListAsync(ct); Check(rows.Count);
            foreach (var p in rows) p.UpdateDetails(p.Name,p.Slug,p.Description,positions[p.Id],now);
        }
        else
        {
            await Parent(r,product!.Value,ct,true);
            if (request.ParentId != null && request.ParentId != product) throw CatalogueRules.Invalid("parentId","Parent does not match route.");
            if (kind == CatalogueKind.Variant)
            {
                var rows = await db.ProductVariants.Where(v => v.ProductId == product && ids.Contains(v.Id)).ToListAsync(ct); Check(rows.Count);
                foreach (var v in rows) v.UpdateDetails(v.Name,v.Description,v.Sku,positions[v.Id]);
            }
            else
            {
                var rows = await db.ProductImages.Where(v => v.ProductId == product && ids.Contains(v.Id)).ToListAsync(ct); Check(rows.Count);
                foreach (var v in rows) v.UpdateDetails(v.ImageUrl,v.AltText,positions[v.Id]);
            }
        }
        return product ?? request.ParentId ?? r;
    },ct);
}