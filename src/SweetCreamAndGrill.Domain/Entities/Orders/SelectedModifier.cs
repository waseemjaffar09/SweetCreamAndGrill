using SweetCreamAndGrill.Domain.Entities.Customization;

namespace SweetCreamAndGrill.Domain.Entities.Orders;

/// <summary>
/// A modifier option selected for one unit of an ordered product, with the quantity of that option.
/// </summary>
public sealed record SelectedModifier(ModifierGroup ModifierGroup, ModifierOption ModifierOption, int Quantity = 1);
