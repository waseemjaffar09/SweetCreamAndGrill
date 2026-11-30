using System.Diagnostics.CodeAnalysis;
using SweetCreamAndGrill.Domain.Common;

namespace SweetCreamAndGrill.Domain.Entities.Menus;

public sealed class Menu : AuditableEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private Menu()
    {
    }
#pragma warning restore CS8618

    public Menu(
        Guid restaurantId,
        string name,
        string slug,
        DateTimeOffset createdAtUtc,
        string? description = null,
        int displayOrder = 0)
        : base(createdAtUtc)
    {
        RestaurantId = Guard.NotEmpty(restaurantId, "Restaurant");
        SetDetails(name, slug, description, displayOrder);
        IsActive = true;
    }

    public Guid RestaurantId { get; private set; }

    public string Name { get; private set; }

    public string Slug { get; private set; }

    public string? Description { get; private set; }

    public int DisplayOrder { get; private set; }

    public bool IsActive { get; private set; }

    public void UpdateDetails(string name, string slug, string? description, int displayOrder, DateTimeOffset updatedAtUtc)
    {
        SetDetails(name, slug, description, displayOrder);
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

    [MemberNotNull(nameof(Name), nameof(Slug))]
    private void SetDetails(string name, string slug, string? description, int displayOrder)
    {
        Name = Guard.Required(name, "Menu name");
        Slug = Guard.Slug(slug);
        Description = Guard.Optional(description);
        DisplayOrder = Guard.NotNegative(displayOrder, "Display order");
    }
}
