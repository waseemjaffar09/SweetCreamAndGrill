using SweetCreamAndGrill.Application.Features.Menus;
using SweetCreamAndGrill.Domain.ValueObjects;

namespace SweetCreamAndGrill.Application.Features.Modifiers;

public sealed class ProductCustomizationValidator(IPublicCatalogue catalogue, CustomizationLimits limits)
{
    public async Task<Preview> ValidateAsync(Guid productId, PreviewRequest request, CancellationToken ct)
        => Validate(await catalogue.Details(productId,ct),request);

    public Preview Validate(ProductDetails details, PreviewRequest request)
    {
        var productId = details.Product.ProductId;
        if (request.ProductId.HasValue && request.ProductId != productId) throw CatalogueRules.Invalid("productId", "Product must match the route.");
        if (request.Quantity < 1 || request.Quantity > limits.MaxQuantity) throw CatalogueRules.Invalid("quantity", $"Choose 1 to {limits.MaxQuantity} units.");
        if (request.SpecialInstructions?.Length > limits.MaxInstructionsLength) throw CatalogueRules.Invalid("specialInstructions", "Instructions are too long.");
        var p = details.Product;
        if (!p.IsAvailable) throw CatalogueRules.Invalid("productId", "The product is unavailable.");
        var variant = details.Variants.SingleOrDefault(v => v.Id == request.ProductVariantId);
        if ((request.ProductVariantId.HasValue || p.HasVariants) && variant?.IsAvailable != true) throw CatalogueRules.Invalid("productVariantId", "Choose an available variant of this product.");
        var groups = details.ModifierGroups.ToDictionary(g => g.ModifierGroupId);
        var supplied = new Dictionary<Guid, Guid[]>();
        foreach (var selection in request.SelectedModifierGroups ?? [])
        {
            if (selection == null || selection.SelectedModifierOptionIds == null || !groups.ContainsKey(selection.ModifierGroupId) || !supplied.TryAdd(selection.ModifierGroupId, selection.SelectedModifierOptionIds))
                throw CatalogueRules.Invalid("selectedModifierGroups", "Each selection must identify a distinct group assigned to this product.");
        }
        var selected = new List<SelectedOption>();
        var warnings = details.Allergens.ToList();
        bool incomplete = warnings.Count == 0;
        foreach (var group in details.ModifierGroups)
        {
            var field = $"selectedModifierGroups.{group.ModifierGroupId}";
            var ids = supplied.GetValueOrDefault(group.ModifierGroupId) ?? [];
            if (group.AvailableOptionsCount < group.MinimumSelections) throw CatalogueRules.Invalid(field, $"Not enough available options for {group.Name}.");
            if (ids.Distinct().Count() != ids.Length) throw CatalogueRules.Invalid(field, "An option may be selected only once.");
            if (ids.Length < group.MinimumSelections || ids.Length > group.MaximumSelections) throw CatalogueRules.Invalid(field, $"Select between {group.MinimumSelections} and {group.MaximumSelections} options for {group.Name}.");
            var options = group.Options.ToDictionary(o => o.ModifierOptionId);
            foreach (var id in ids)
            {
                if (!options.TryGetValue(id,out var option) || !option.IsAvailable) throw CatalogueRules.Invalid(field, "The selected option is unavailable or does not belong to this group.");
                selected.Add(new(group.ModifierGroupId,group.Name,id,option.Name,option.AdditionalPrice));
                warnings.AddRange(option.Allergens);
                incomplete |= option.Allergens.Length == 0;
            }
        }
        var price = new Money(variant?.Price ?? p.BasePrice,p.CurrencyCode);
        var extras = new Money(selected.Sum(x => x.AdditionalPrice),p.CurrencyCode);
        var unit = price + extras;
        var known = warnings.GroupBy(w => w.AllergenId).Select(g => g.First() with { MayContain = g.All(w => w.MayContain) }).OrderBy(w => w.Name).ThenBy(w => w.AllergenId).ToArray();
        return new(p.ProductId,p.Name,variant?.Id,variant?.Name,p.CurrencyCode,request.Quantity,price.Amount,extras.Amount,unit.Amount,(unit * request.Quantity).Amount,selected.ToArray(),known,incomplete);
    }
}