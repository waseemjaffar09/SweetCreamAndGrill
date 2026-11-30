using System.Diagnostics.CodeAnalysis;
using SweetCreamAndGrill.Domain.Common;
using SweetCreamAndGrill.Domain.Exceptions;

namespace SweetCreamAndGrill.Domain.Entities.Menus;

/// <summary>
/// Menu category. Supports parent/child categories.
/// Direct self-reference is prevented here; cross-menu parent validation and circular hierarchy
/// detection require the full hierarchy and are enforced by the Application layer.
/// </summary>
public sealed class Category : AuditableEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private Category()
    {
    }
#pragma warning restore CS8618

    public Category(
        Guid menuId,
        string name,
        string slug,
        DateTimeOffset createdAtUtc,
        Guid? parentCategoryId = null,
        string? description = null,
        string? imageUrl = null,
        int displayOrder = 0)
        : base(createdAtUtc)
    {
        MenuId = Guard.NotEmpty(menuId, "Menu");
        SetDetails(name, slug, description, imageUrl, displayOrder);
        SetParent(parentCategoryId);
        IsActive = true;
    }

    public Guid MenuId { get; private set; }

    public Guid? ParentCategoryId { get; private set; }

    public string Name { get; private set; }

    public string Slug { get; private set; }

    public string? Description { get; private set; }

    public string? ImageUrl { get; private set; }

    public int DisplayOrder { get; private set; }

    public bool IsActive { get; private set; }

    public void UpdateDetails(
        string name,
        string slug,
        string? description,
        string? imageUrl,
        int displayOrder,
        DateTimeOffset updatedAtUtc)
    {
        SetDetails(name, slug, description, imageUrl, displayOrder);
        MarkUpdated(updatedAtUtc);
    }

    public void MoveToParent(Guid? parentCategoryId, DateTimeOffset updatedAtUtc)
    {
        SetParent(parentCategoryId);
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

    private void SetParent(Guid? parentCategoryId)
    {
        if (parentCategoryId == Guid.Empty)
        {
            throw new DomainException("Parent category identifier is invalid.");
        }

        if (parentCategoryId == Id)
        {
            throw new DomainException("A category cannot be its own parent.");
        }

        ParentCategoryId = parentCategoryId;
    }

    [MemberNotNull(nameof(Name), nameof(Slug))]
    private void SetDetails(string name, string slug, string? description, string? imageUrl, int displayOrder)
    {
        Name = Guard.Required(name, "Category name");
        Slug = Guard.Slug(slug);
        Description = Guard.Optional(description);
        ImageUrl = Guard.Optional(imageUrl);
        DisplayOrder = Guard.NotNegative(displayOrder, "Display order");
    }
}
