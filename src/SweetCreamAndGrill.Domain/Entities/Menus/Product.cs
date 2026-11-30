using System.Diagnostics.CodeAnalysis;
using SweetCreamAndGrill.Domain.Common;
using SweetCreamAndGrill.Domain.Exceptions;

namespace SweetCreamAndGrill.Domain.Entities.Menus;

/// <summary>
/// Sellable menu product.
/// <list type="bullet">
/// <item><see cref="IsActive"/> = false: hidden from the menu by staff (can be reactivated).</item>
/// <item><see cref="IsAvailable"/> = false: temporarily sold out, still shown on the menu.</item>
/// <item><see cref="IsArchived"/> = true: permanently retired; kept for historical orders, cannot be reactivated.</item>
/// </list>
/// </summary>
public sealed class Product : AuditableEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private Product()
    {
    }
#pragma warning restore CS8618

    public Product(
        Guid categoryId,
        string name,
        string slug,
        decimal basePrice,
        DateTimeOffset createdAtUtc,
        string? description = null,
        int displayOrder = 0)
        : base(createdAtUtc)
    {
        CategoryId = Guard.NotEmpty(categoryId, "Category");
        SetDetails(name, slug, description, displayOrder);
        BasePrice = Guard.NotNegativeAmount(basePrice, "Product price");
        IsActive = true;
        IsAvailable = true;
    }

    public Guid CategoryId { get; private set; }

    public string Name { get; private set; }

    public string Slug { get; private set; }

    public string? Description { get; private set; }

    public decimal BasePrice { get; private set; }

    public int DisplayOrder { get; private set; }

    public bool IsActive { get; private set; }

    public bool IsAvailable { get; private set; }

    public bool IsFeatured { get; private set; }

    public bool IsArchived { get; private set; }

    public bool IsOrderable => IsActive && IsAvailable && !IsArchived;

    public void UpdateDetails(string name, string slug, string? description, int displayOrder, DateTimeOffset updatedAtUtc)
    {
        EnsureNotArchived();
        SetDetails(name, slug, description, displayOrder);
        MarkUpdated(updatedAtUtc);
    }

    public void MoveToCategory(Guid categoryId, DateTimeOffset updatedAtUtc)
    {
        EnsureNotArchived();
        CategoryId = Guard.NotEmpty(categoryId, "Category");
        MarkUpdated(updatedAtUtc);
    }

    public void UpdatePrice(decimal basePrice, DateTimeOffset updatedAtUtc)
    {
        EnsureNotArchived();
        BasePrice = Guard.NotNegativeAmount(basePrice, "Product price");
        MarkUpdated(updatedAtUtc);
    }

    public void MarkAvailable(DateTimeOffset updatedAtUtc)
    {
        EnsureNotArchived();
        IsAvailable = true;
        MarkUpdated(updatedAtUtc);
    }

    public void MarkUnavailable(DateTimeOffset updatedAtUtc)
    {
        IsAvailable = false;
        MarkUpdated(updatedAtUtc);
    }

    public void SetFeatured(bool isFeatured, DateTimeOffset updatedAtUtc)
    {
        if (isFeatured)
        {
            EnsureNotArchived();
        }

        IsFeatured = isFeatured;
        MarkUpdated(updatedAtUtc);
    }

    public void Activate(DateTimeOffset updatedAtUtc)
    {
        EnsureNotArchived();
        IsActive = true;
        MarkUpdated(updatedAtUtc);
    }

    public void Deactivate(DateTimeOffset updatedAtUtc)
    {
        IsActive = false;
        MarkUpdated(updatedAtUtc);
    }

    public void Archive(DateTimeOffset updatedAtUtc)
    {
        IsArchived = true;
        IsActive = false;
        IsFeatured = false;
        MarkUpdated(updatedAtUtc);
    }

    private void EnsureNotArchived()
    {
        if (IsArchived)
        {
            throw new DomainException("Archived products cannot be modified.");
        }
    }

    [MemberNotNull(nameof(Name), nameof(Slug))]
    private void SetDetails(string name, string slug, string? description, int displayOrder)
    {
        Name = Guard.Required(name, "Product name");
        Slug = Guard.Slug(slug);
        Description = Guard.Optional(description);
        DisplayOrder = Guard.NotNegative(displayOrder, "Display order");
    }
}
