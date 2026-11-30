using System.Diagnostics.CodeAnalysis;
using SweetCreamAndGrill.Domain.Common;
using SweetCreamAndGrill.Domain.Enums;
using SweetCreamAndGrill.Domain.Exceptions;

namespace SweetCreamAndGrill.Domain.Entities.Customization;

/// <summary>
/// Reusable, data-driven group of customization options (e.g. "Choose your sauce") that can be
/// assigned to many products through <see cref="ProductModifierGroup"/>.
/// A group is required when <see cref="MinimumSelections"/> is greater than zero.
/// </summary>
public sealed class ModifierGroup : AuditableEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private ModifierGroup()
    {
    }
#pragma warning restore CS8618

    public ModifierGroup(
        Guid restaurantId,
        string name,
        ModifierSelectionType selectionType,
        int minimumSelections,
        int maximumSelections,
        DateTimeOffset createdAtUtc,
        string? description = null,
        int displayOrder = 0)
        : base(createdAtUtc)
    {
        RestaurantId = Guard.NotEmpty(restaurantId, "Restaurant");
        SetDetails(name, description, displayOrder);
        SetSelectionRules(selectionType, minimumSelections, maximumSelections);
        IsActive = true;
    }

    public Guid RestaurantId { get; private set; }

    public string Name { get; private set; }

    public string? Description { get; private set; }

    public ModifierSelectionType SelectionType { get; private set; }

    public int MinimumSelections { get; private set; }

    public int MaximumSelections { get; private set; }

    public int DisplayOrder { get; private set; }

    public bool IsActive { get; private set; }

    public bool IsRequired => MinimumSelections > 0;

    /// <summary>
    /// Validates a combination of selection type and selection bounds.
    /// Used for the group itself and for product-specific overrides.
    /// </summary>
    public static void ValidateSelectionRules(ModifierSelectionType selectionType, int minimumSelections, int maximumSelections)
    {
        Guard.DefinedEnum(selectionType, "Modifier selection type");

        if (minimumSelections < 0)
        {
            throw new DomainException("Minimum selections cannot be negative.");
        }

        if (maximumSelections <= 0)
        {
            throw new DomainException("Maximum selections must be greater than zero.");
        }

        if (maximumSelections < minimumSelections)
        {
            throw new DomainException("Maximum selections must be greater than or equal to minimum selections.");
        }

        if (selectionType == ModifierSelectionType.Single && maximumSelections > 1)
        {
            throw new DomainException("A single-selection modifier group cannot allow more than one selection.");
        }
    }

    public void UpdateDetails(string name, string? description, int displayOrder, DateTimeOffset updatedAtUtc)
    {
        SetDetails(name, description, displayOrder);
        MarkUpdated(updatedAtUtc);
    }

    public void UpdateSelectionRules(
        ModifierSelectionType selectionType,
        int minimumSelections,
        int maximumSelections,
        DateTimeOffset updatedAtUtc)
    {
        SetSelectionRules(selectionType, minimumSelections, maximumSelections);
        MarkUpdated(updatedAtUtc);
    }

    public void Activate(DateTimeOffset updatedAtUtc)
    {
        IsActive = true;
        MarkUpdated(updatedAtUtc);
    }

    public void Deactivate(DateTimeOffset updatedAtUtc)
    {
        IsActive = false;
        MarkUpdated(updatedAtUtc);
    }

    private void SetSelectionRules(ModifierSelectionType selectionType, int minimumSelections, int maximumSelections)
    {
        ValidateSelectionRules(selectionType, minimumSelections, maximumSelections);
        SelectionType = selectionType;
        MinimumSelections = minimumSelections;
        MaximumSelections = maximumSelections;
    }

    [MemberNotNull(nameof(Name))]
    private void SetDetails(string name, string? description, int displayOrder)
    {
        Name = Guard.Required(name, "Modifier group name");
        Description = Guard.Optional(description);
        DisplayOrder = Guard.NotNegative(displayOrder, "Display order");
    }
}
