using SweetCreamAndGrill.Domain.Common;
using SweetCreamAndGrill.Domain.Exceptions;

namespace SweetCreamAndGrill.Domain.Entities.Customization;

/// <summary>
/// Assigns a reusable <see cref="ModifierGroup"/> to a product, with optional product-specific
/// minimum/maximum selection overrides. Effective rules must always satisfy the group's selection type.
/// </summary>
public sealed class ProductModifierGroup : BaseEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private ProductModifierGroup()
    {
    }
#pragma warning restore CS8618

    public ProductModifierGroup(
        Guid productId,
        ModifierGroup modifierGroup,
        int displayOrder = 0,
        int? minimumSelectionsOverride = null,
        int? maximumSelectionsOverride = null)
    {
        ArgumentNullException.ThrowIfNull(modifierGroup);

        ProductId = Guard.NotEmpty(productId, "Product");
        ModifierGroupId = modifierGroup.Id;
        DisplayOrder = Guard.NotNegative(displayOrder, "Display order");
        SetSelectionOverrides(modifierGroup, minimumSelectionsOverride, maximumSelectionsOverride);
        IsActive = true;
    }

    public Guid ProductId { get; private set; }

    public Guid ModifierGroupId { get; private set; }

    public int DisplayOrder { get; private set; }

    public int? MinimumSelectionsOverride { get; private set; }

    public int? MaximumSelectionsOverride { get; private set; }

    public bool IsActive { get; private set; }

    public void SetSelectionOverrides(ModifierGroup modifierGroup, int? minimumSelectionsOverride, int? maximumSelectionsOverride)
    {
        EnsureAssignedGroup(modifierGroup);

        ModifierGroup.ValidateSelectionRules(
            modifierGroup.SelectionType,
            minimumSelectionsOverride ?? modifierGroup.MinimumSelections,
            maximumSelectionsOverride ?? modifierGroup.MaximumSelections);

        MinimumSelectionsOverride = minimumSelectionsOverride;
        MaximumSelectionsOverride = maximumSelectionsOverride;
    }

    public int GetEffectiveMinimumSelections(ModifierGroup modifierGroup)
    {
        EnsureAssignedGroup(modifierGroup);
        return MinimumSelectionsOverride ?? modifierGroup.MinimumSelections;
    }

    public int GetEffectiveMaximumSelections(ModifierGroup modifierGroup)
    {
        EnsureAssignedGroup(modifierGroup);
        return MaximumSelectionsOverride ?? modifierGroup.MaximumSelections;
    }

    public bool IsRequired(ModifierGroup modifierGroup) => GetEffectiveMinimumSelections(modifierGroup) > 0;

    /// <summary>
    /// Validates the total number of selections (sum of option quantities) made in this group for one product unit.
    /// </summary>
    public void ValidateSelectionCount(ModifierGroup modifierGroup, int selectionCount)
    {
        var minimum = GetEffectiveMinimumSelections(modifierGroup);
        var maximum = GetEffectiveMaximumSelections(modifierGroup);

        if (selectionCount < minimum)
        {
            throw new DomainException($"'{modifierGroup.Name}' requires at least {minimum} selection(s).");
        }

        if (selectionCount > maximum)
        {
            throw new DomainException($"'{modifierGroup.Name}' allows at most {maximum} selection(s).");
        }
    }

    public void UpdateDisplayOrder(int displayOrder) =>
        DisplayOrder = Guard.NotNegative(displayOrder, "Display order");

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    private void EnsureAssignedGroup(ModifierGroup modifierGroup)
    {
        ArgumentNullException.ThrowIfNull(modifierGroup);

        if (modifierGroup.Id != ModifierGroupId)
        {
            throw new DomainException("The modifier group does not match this product assignment.");
        }
    }
}
