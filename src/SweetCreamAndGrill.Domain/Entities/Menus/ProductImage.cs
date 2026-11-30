using SweetCreamAndGrill.Domain.Common;

namespace SweetCreamAndGrill.Domain.Entities.Menus;

public sealed class ProductImage : BaseEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private ProductImage()
    {
    }
#pragma warning restore CS8618

    public ProductImage(Guid productId, string imageUrl, string? altText = null, int displayOrder = 0, bool isPrimary = false)
    {
        ProductId = Guard.NotEmpty(productId, "Product");
        ImageUrl = Guard.Required(imageUrl, "Image URL");
        AltText = Guard.Optional(altText);
        DisplayOrder = Guard.NotNegative(displayOrder, "Display order");
        IsPrimary = isPrimary;
        IsActive = true;
    }

    public Guid ProductId { get; private set; }

    public string ImageUrl { get; private set; }

    public string? AltText { get; private set; }

    public int DisplayOrder { get; private set; }

    public bool IsPrimary { get; private set; }

    public bool IsActive { get; private set; }

    public void UpdateDetails(string imageUrl, string? altText, int displayOrder)
    {
        ImageUrl = Guard.Required(imageUrl, "Image URL");
        AltText = Guard.Optional(altText);
        DisplayOrder = Guard.NotNegative(displayOrder, "Display order");
    }

    public void SetPrimary(bool isPrimary) => IsPrimary = isPrimary;

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;
}
