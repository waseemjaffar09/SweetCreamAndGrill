using SweetCreamAndGrill.Domain.Common;
using SweetCreamAndGrill.Domain.Enums;
using SweetCreamAndGrill.Domain.Exceptions;

namespace SweetCreamAndGrill.Domain.Entities.Orders;

/// <summary>
/// Snapshot of a modifier option selected for an order item. Names and prices are historical
/// and do not change when the menu is updated.
/// </summary>
public sealed class OrderItemModifier : BaseEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private OrderItemModifier()
    {
    }
#pragma warning restore CS8618

    private OrderItemModifier(
        Guid orderItemId,
        Guid modifierGroupId,
        Guid modifierOptionId,
        string modifierGroupName,
        string modifierOptionName,
        decimal additionalPrice,
        int quantity)
    {
        OrderItemId = orderItemId;
        ModifierGroupId = modifierGroupId;
        ModifierOptionId = modifierOptionId;
        ModifierGroupName = modifierGroupName;
        ModifierOptionName = modifierOptionName;
        AdditionalPrice = additionalPrice;
        Quantity = quantity;
    }

    public Guid OrderItemId { get; private set; }

    public Guid ModifierGroupId { get; private set; }

    public Guid ModifierOptionId { get; private set; }

    public string ModifierGroupName { get; private set; }

    public string ModifierOptionName { get; private set; }

    public decimal AdditionalPrice { get; private set; }

    public int Quantity { get; private set; }

    public decimal LineTotal => AdditionalPrice * Quantity;

    internal static OrderItemModifier Create(Guid orderItemId, SelectedModifier selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        ArgumentNullException.ThrowIfNull(selection.ModifierGroup);
        ArgumentNullException.ThrowIfNull(selection.ModifierOption);

        var group = selection.ModifierGroup;
        var option = selection.ModifierOption;

        if (option.ModifierGroupId != group.Id)
        {
            throw new DomainException($"Modifier option '{option.Name}' does not belong to '{group.Name}'.");
        }

        if (!group.IsActive)
        {
            throw new DomainException($"Modifier group '{group.Name}' is not available.");
        }

        if (!option.IsSelectable)
        {
            throw new DomainException($"Modifier option '{option.Name}' is not available.");
        }

        if (selection.Quantity <= 0)
        {
            throw new DomainException("Modifier quantity must be greater than zero.");
        }

        if (group.SelectionType == ModifierSelectionType.Single && selection.Quantity > 1)
        {
            throw new DomainException($"'{group.Name}' allows only a single selection.");
        }

        return new OrderItemModifier(
            orderItemId,
            group.Id,
            option.Id,
            group.Name,
            option.Name,
            option.AdditionalPrice,
            selection.Quantity);
    }
}
