using System.Diagnostics.CodeAnalysis;
using SweetCreamAndGrill.Domain.Common;

namespace SweetCreamAndGrill.Domain.Entities.Menus;

/// <summary>
/// Size or variant of a product. <see cref="Price"/> is the full price of the variant and
/// replaces <see cref="Product.BasePrice"/> when selected; it is not an additional charge.
/// </summary>
public sealed class ProductVariant : BaseEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private ProductVariant()
    {
    }
#pragma warning restore CS8618

    public ProductVariant(
        Guid productId,
        string name,
        decimal price,
        string? description = null,
        string? sku = null,
        int displayOrder = 0,
        bool isDefault = false)
    {
        ProductId = Guard.NotEmpty(productId, "Product");
        SetDetails(name, description, sku, displayOrder);
        Price = Guard.NotNegativeAmount(price, "Variant price");
        IsDefault = isDefault;
        IsActive = true;
        IsAvailable = true;
    }

    public Guid ProductId { get; private set; }

    public string Name { get; private set; }

    public string? Description { get; private set; }

    public decimal Price { get; private set; }

    public string? Sku { get; private set; }

    public int DisplayOrder { get; private set; }

    public bool IsDefault { get; private set; }

    public bool IsActive { get; private set; }

    public bool IsAvailable { get; private set; }

    public bool IsOrderable => IsActive && IsAvailable;

    public void UpdateDetails(string name, string? description, string? sku, int displayOrder) =>
        SetDetails(name, description, sku, displayOrder);

    public void UpdatePrice(decimal price) => Price = Guard.NotNegativeAmount(price, "Variant price");

    public void SetDefault(bool isDefault) => IsDefault = isDefault;

    public void MarkAvailable() => IsAvailable = true;

    public void MarkUnavailable() => IsAvailable = false;

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    [MemberNotNull(nameof(Name))]
    private void SetDetails(string name, string? description, string? sku, int displayOrder)
    {
        Name = Guard.Required(name, "Variant name");
        Description = Guard.Optional(description);
        Sku = Guard.Optional(sku);
        DisplayOrder = Guard.NotNegative(displayOrder, "Display order");
    }
}
