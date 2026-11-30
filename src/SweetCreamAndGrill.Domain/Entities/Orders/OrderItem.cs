using SweetCreamAndGrill.Domain.Common;
using SweetCreamAndGrill.Domain.Entities.Menus;
using SweetCreamAndGrill.Domain.Exceptions;
using SweetCreamAndGrill.Domain.ValueObjects;

namespace SweetCreamAndGrill.Domain.Entities.Orders;

/// <summary>
/// Ordered product line. Product name, variant name and prices are historical snapshots.
/// <para>UnitPrice = variant price when a variant is selected, otherwise product base price.</para>
/// <para>ModifierTotal = Σ(modifier price × modifier quantity) for one product unit.</para>
/// <para>TotalPrice = (UnitPrice + ModifierTotal) × Quantity.</para>
/// </summary>
public sealed class OrderItem : BaseEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private OrderItem()
    {
    }
#pragma warning restore CS8618

    private readonly List<OrderItemModifier> _orderItemModifiers = [];

    private OrderItem(
        Guid orderId,
        Guid productId,
        Guid? productVariantId,
        string productName,
        string? variantName,
        decimal unitPrice,
        string? specialInstructions)
    {
        OrderId = orderId;
        ProductId = productId;
        ProductVariantId = productVariantId;
        ProductName = productName;
        VariantName = variantName;
        UnitPrice = unitPrice;
        SpecialInstructions = specialInstructions;
    }

    public Guid OrderId { get; private set; }

    public Guid ProductId { get; private set; }

    public Guid? ProductVariantId { get; private set; }

    public string ProductName { get; private set; }

    public string? VariantName { get; private set; }

    public int Quantity { get; private set; }

    public decimal UnitPrice { get; private set; }

    public decimal ModifierTotal { get; private set; }

    public decimal TotalPrice { get; private set; }

    public string? SpecialInstructions { get; private set; }

    public IReadOnlyCollection<OrderItemModifier> OrderItemModifiers => _orderItemModifiers.AsReadOnly();

    internal static OrderItem Create(
        Guid orderId,
        Product product,
        ProductVariant? variant,
        int quantity,
        IEnumerable<SelectedModifier>? modifiers,
        string? specialInstructions)
    {
        ArgumentNullException.ThrowIfNull(product);

        if (!product.IsOrderable)
        {
            throw new DomainException($"Product '{product.Name}' is not available for ordering.");
        }

        var unitPrice = product.BasePrice;

        if (variant is not null)
        {
            if (variant.ProductId != product.Id)
            {
                throw new DomainException($"Variant '{variant.Name}' does not belong to product '{product.Name}'.");
            }

            if (!variant.IsOrderable)
            {
                throw new DomainException($"Variant '{variant.Name}' is not available for ordering.");
            }

            unitPrice = variant.Price;
        }

        var item = new OrderItem(
            orderId,
            product.Id,
            variant?.Id,
            product.Name,
            variant?.Name,
            unitPrice,
            Guard.Optional(specialInstructions));

        foreach (var selection in modifiers ?? [])
        {
            var modifier = OrderItemModifier.Create(item.Id, selection);

            if (item._orderItemModifiers.Any(m => m.ModifierOptionId == modifier.ModifierOptionId))
            {
                throw new DomainException(
                    $"Modifier option '{modifier.ModifierOptionName}' was selected more than once; use its quantity instead.");
            }

            item._orderItemModifiers.Add(modifier);
        }

        item.ModifierTotal = Money.Round(item._orderItemModifiers.Sum(m => m.LineTotal));
        item.SetQuantity(quantity);
        return item;
    }

    internal decimal CalculateTotalPrice(int quantity)
    {
        EnsureValidQuantity(quantity);
        return Money.Round((UnitPrice + ModifierTotal) * quantity);
    }

    internal void SetQuantity(int quantity)
    {
        TotalPrice = CalculateTotalPrice(quantity);
        Quantity = quantity;
    }

    private static void EnsureValidQuantity(int quantity)
    {
        if (quantity <= 0)
        {
            throw new DomainException("Quantity must be greater than zero.");
        }
    }
}
