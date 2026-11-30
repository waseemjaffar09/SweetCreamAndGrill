using Microsoft.EntityFrameworkCore;
using SweetCreamAndGrill.Application.Common.Exceptions;
using SweetCreamAndGrill.Application.Features.Menus;
using SweetCreamAndGrill.Application.Features.Modifiers;
using SweetCreamAndGrill.Domain.Entities.Customization;
using SweetCreamAndGrill.Domain.Entities.Allergens;
using SweetCreamAndGrill.Domain.Enums;
using SweetCreamAndGrill.Domain.Exceptions;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Catalogue;

internal sealed partial class CatalogueService : IModifierManagement
{
    private async Task<ModifierGroup> Group(Guid restaurantId, Guid id, CancellationToken ct) =>
        await db.ModifierGroups.SingleOrDefaultAsync(g => g.RestaurantId == restaurantId && g.Id == id, ct) ?? throw new NotFoundException("Modifier group", id);

    public async Task<Page<GroupDto>> Groups(Guid? id, string? search, bool? active, ModifierSelectionType? type, int page, int size, CancellationToken ct)
    {
        var r = await Location(ct);
        var q = db.ModifierGroups.AsNoTracking().Where(g => g.RestaurantId == r && (id == null || g.Id == id) && (active == null || g.IsActive == active) && (type == null || g.SelectionType == type));
        if (search?.Trim() is { Length: > 0 } term) q = q.Where(g => g.Name.Contains(term));
        var count = await q.CountAsync(ct);
        var rows = await q.OrderBy(g => g.DisplayOrder).ThenBy(g => g.Id).Skip((page-1)*size).Take(size).Select(g => new GroupDto(g.Id,g.RestaurantId,g.Name,g.Description,g.SelectionType,g.MinimumSelections,g.MaximumSelections,g.DisplayOrder,g.IsActive,g.CreatedAtUtc,g.UpdatedAtUtc)).ToArrayAsync(ct);
        return new(rows,page,size,count);
    }
    private async Task CheckSharedRules(ModifierGroup g, int defaults, CancellationToken ct)
    {
        if (defaults > g.MaximumSelections) throw new ConflictException("Too many defaults for this group.");
        var links = await db.ProductModifierGroups.AsNoTracking().Where(a => a.ModifierGroupId == g.Id).ToArrayAsync(ct);
        foreach (var a in links)
        {
            var min = a.GetEffectiveMinimumSelections(g);
            var max = a.GetEffectiveMaximumSelections(g);
            try { ModifierGroup.ValidateSelectionRules(g.SelectionType,min,max); }
            catch (DomainException) { throw new ConflictException("Existing product overrides conflict with the new rules."); }
            if (defaults > max) throw new ConflictException("Defaults exceed a product-specific maximum.");
            if (!g.IsActive && a.IsActive && min > 0) throw new ConflictException("Remove required assignments before disabling the group.");
        }
    }
    private Task<int> Defaults(Guid group,CancellationToken ct) => db.ModifierOptions.CountAsync(o => o.ModifierGroupId == group && o.IsDefault,ct);
    public Task<Guid> SaveGroup(Guid? id, GroupInput x, DateTimeOffset? revision, CancellationToken ct) => Write("ModifierGroupSaved",async r =>
    {
        var now = clock.GetUtcNow();
        if (id == null) { var added = new ModifierGroup(r,x.Name,x.SelectionType,x.MinimumSelections,x.MaximumSelections,now,x.Description,x.DisplayOrder); db.ModifierGroups.Add(added); return added.Id; }
        var g = await Group(r,id.Value,ct);
        Revision(g.UpdatedAtUtc,revision);
        g.UpdateDetails(x.Name,x.Description,x.DisplayOrder,now);
        g.UpdateSelectionRules(x.SelectionType,x.MinimumSelections,x.MaximumSelections,now);
        await CheckSharedRules(g,await Defaults(g.Id,ct),ct);
        return g.Id;
    },ct);
    public Task GroupStatus(Guid id, bool active, CancellationToken ct) => Write("ModifierGroupStatusChanged",async r =>
    {
        var g = await Group(r,id,ct);
        if (active) g.Activate(clock.GetUtcNow()); else g.Deactivate(clock.GetUtcNow());
        await CheckSharedRules(g,await Defaults(id,ct),ct);
        return id;
    },ct);
    public async Task<OptionDto[]> Options(Guid group, CancellationToken ct)
    {
        await Group(await Location(ct),group,ct);
        return await db.ModifierOptions.AsNoTracking().Where(o => o.ModifierGroupId == group).OrderBy(o => o.DisplayOrder).ThenBy(o => o.Id).Select(o => new OptionDto(o.Id,o.ModifierGroupId,o.Name,o.Description,o.AdditionalPrice,o.DisplayOrder,o.IsDefault,o.IsActive,o.IsAvailable,o.CreatedAtUtc,o.UpdatedAtUtc)).ToArrayAsync(ct);
    }
    public Task<Guid> SaveOption(Guid group, Guid? id, OptionInput x, DateTimeOffset? revision, CancellationToken ct) => Write("ModifierOptionDetailsAndPriceSaved",async r =>
    {
        var g = await Group(r,group,ct);
        CatalogueRules.Price(x.AdditionalPrice);
        var now = clock.GetUtcNow();
        var q = db.ModifierOptions.Where(o => o.ModifierGroupId == group);
        var o = id == null ? new ModifierOption(group,x.Name,x.AdditionalPrice,now) : await q.SingleOrDefaultAsync(o => o.Id == id,ct) ?? throw new NotFoundException("Modifier option",id);
        if (id == null) db.ModifierOptions.Add(o); else Revision(o.UpdatedAtUtc,revision);
        if (x.IsDefault && !o.IsSelectable) throw CatalogueRules.Invalid("isDefault","Default options must be active and available.");
        var others = await q.Where(other => other.Id != o.Id && other.IsDefault).ToListAsync(ct);
        if (x.IsDefault && g.SelectionType == ModifierSelectionType.Single) foreach (var other in others) other.SetDefault(false,now);
        o.UpdateDetails(x.Name,x.Description,x.DisplayOrder,now); o.UpdatePrice(x.AdditionalPrice,now); o.SetDefault(x.IsDefault,now);
        await CheckSharedRules(g,others.Count(other => other.IsDefault) + (x.IsDefault ? 1 : 0),ct);
        return o.Id;
    },ct);
    public Task OptionState(Guid group, Guid id, bool? active, bool? available, CancellationToken ct) => Write(available.HasValue ? "ModifierOptionAvailabilityChanged" : "ModifierOptionStatusChanged",async r =>
    {
        await Group(r,group,ct);
        var o = await db.ModifierOptions.SingleOrDefaultAsync(o => o.ModifierGroupId == group && o.Id == id,ct) ?? throw new NotFoundException("Modifier option",id);
        var now = clock.GetUtcNow();
        if (active == true) o.Activate(now); else if (active == false) { o.Deactivate(now); o.SetDefault(false,now); }
        if (available == true) o.MarkAvailable(now); else if (available == false) o.MarkUnavailable(now);
        return id;
    },ct);
    public async Task<LinkDto[]> Links(Guid? product, Guid? group, CancellationToken ct)
    {
        var r = await Location(ct);
        if (product.HasValue) await Parent(r,product.Value,ct);
        if (group.HasValue) await Group(r,group.Value,ct);
        var groupId = group;
        return await (from a in db.ProductModifierGroups.AsNoTracking()
            join p in P(r) on a.ProductId equals p.Id
            join g in db.ModifierGroups on a.ModifierGroupId equals g.Id
            where g.RestaurantId == r && (product == null || a.ProductId == product) && (groupId == null || a.ModifierGroupId == groupId)
            orderby a.DisplayOrder,a.Id
            select new LinkDto(a.Id,p.Id,p.Name,g.Id,g.Name,a.DisplayOrder,a.MinimumSelectionsOverride,a.MaximumSelectionsOverride,a.IsActive)).ToArrayAsync(ct);
    }
    public Task<Guid> SaveLink(Guid product, Guid? id, LinkInput? x, CancellationToken ct) => Write("ProductModifierAssignmentChanged",async r =>
    {
        await Parent(r,product,ct,true);
        var q = db.ProductModifierGroups.Where(a => a.ProductId == product);
        var a = id.HasValue ? await q.SingleOrDefaultAsync(a => a.Id == id,ct) ?? throw new NotFoundException("Product assignment",id) : await q.SingleOrDefaultAsync(a => a.ModifierGroupId == x!.ModifierGroupId,ct);
        var g = await Group(r,a?.ModifierGroupId ?? x!.ModifierGroupId,ct);
        if (x == null) { a!.Deactivate(); return a.Id; }
        if (g.Id != x.ModifierGroupId) throw CatalogueRules.Invalid("modifierGroupId","Cannot change the group of an existing assignment.");
        if (id == null && a?.IsActive == true) throw new ConflictException("Group already assigned.");
        if (a == null) { a = new ProductModifierGroup(product,g,x.DisplayOrder,x.MinimumSelectionsOverride,x.MaximumSelectionsOverride); db.ProductModifierGroups.Add(a); }
        else { a.SetSelectionOverrides(g,x.MinimumSelectionsOverride,x.MaximumSelectionsOverride); a.UpdateDisplayOrder(x.DisplayOrder); }
        if (x.IsActive && !g.IsActive) throw new ConflictException("Activate the modifier group first.");
        if (await Defaults(g.Id,ct) > a.GetEffectiveMaximumSelections(g)) throw new ConflictException("Group defaults exceed the product maximum.");
        if (x.IsActive) a.Activate(); else a.Deactivate();
        return a.Id;
    },ct);
    private async Task OwnOption(Guid r,Guid id,CancellationToken ct)
    {
        if (!await (from o in db.ModifierOptions join g in db.ModifierGroups on o.ModifierGroupId equals g.Id where o.Id == id && g.RestaurantId == r select o.Id).AnyAsync(ct)) throw new NotFoundException("Modifier option",id);
    }
    public async Task<WarningDto[]> OptionWarnings(Guid id,CancellationToken ct)
    {
        await OwnOption(await Location(ct),id,ct);
        return await (from w in db.ModifierOptionAllergens.AsNoTracking() join a in db.Allergens on w.AllergenId equals a.Id where w.ModifierOptionId == id orderby a.Name,a.Id select new WarningDto(a.Id,a.Name,a.Code,w.MayContain)).ToArrayAsync(ct);
    }
    public Task ReplaceWarnings(Guid id, Assignment[] items,CancellationToken ct) => Write("ModifierOptionAllergensReplaced",async r =>
    {
        await OwnOption(r,id,ct);
        if (items.Any(a => a == null) || items.Select(a => a.AllergenId).Distinct().Count() != items.Length) throw CatalogueRules.Invalid("allergens","Assignments must be unique.");
        var ids = items.Select(a => a.AllergenId).ToArray();
        var old = await db.ModifierOptionAllergens.Where(w => w.ModifierOptionId == id).ToDictionaryAsync(w => w.AllergenId,ct);
        var retained = old.Keys.ToArray();
        if (await db.Allergens.CountAsync(a => ids.Contains(a.Id) && (a.IsActive || retained.Contains(a.Id)),ct) != ids.Length) throw CatalogueRules.Invalid("allergens","Unknown or inactive allergen.");
        foreach (var x in items) { if (old.Remove(x.AllergenId,out var w)) w.SetMayContain(x.MayContain); else db.ModifierOptionAllergens.Add(new ModifierOptionAllergen(id,x.AllergenId,x.MayContain)); }
        db.ModifierOptionAllergens.RemoveRange(old.Values); return id;
    },ct);
    public Task Sort(Guid? group,Guid? product,ReorderRequest x,CancellationToken ct) => Write("ModifierDisplayOrderChanged",async r =>
    {
        if (x.Items.Any(i => i == null || i.DisplayOrder < 0) || x.Items.Select(i => i.Id).Distinct().Count() != x.Items.Length || (x.ParentId.HasValue && x.ParentId != (group ?? product ?? r))) throw CatalogueRules.Invalid("items","Invalid positions, scope or duplicate identifiers.");
        var order = x.Items.ToDictionary(i => i.Id,i => i.DisplayOrder); var ids = order.Keys.ToArray();
        void Check(int n) { if (n != ids.Length) throw CatalogueRules.Invalid("items","All identifiers must belong to this parent."); }
        if (product.HasValue) { await Parent(r,product.Value,ct,true); var rows = await db.ProductModifierGroups.Where(a => a.ProductId == product && ids.Contains(a.Id)).ToListAsync(ct); Check(rows.Count); foreach (var a in rows) a.UpdateDisplayOrder(order[a.Id]); }
        else if (group.HasValue) { await Group(r,group.Value,ct); var rows = await db.ModifierOptions.Where(o => o.ModifierGroupId == group && ids.Contains(o.Id)).ToListAsync(ct); Check(rows.Count); foreach (var o in rows) o.UpdateDetails(o.Name,o.Description,order[o.Id],clock.GetUtcNow()); }
        else { var rows = await db.ModifierGroups.Where(g => g.RestaurantId == r && ids.Contains(g.Id)).ToListAsync(ct); Check(rows.Count); foreach (var g in rows) g.UpdateDetails(g.Name,g.Description,order[g.Id],clock.GetUtcNow()); }
        return group ?? product ?? r;
    },ct);
}