using System.Diagnostics.CodeAnalysis;
using SweetCreamAndGrill.Domain.Common;

namespace SweetCreamAndGrill.Domain.Entities.Customization;

public sealed class ModifierOption : AuditableEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private ModifierOption()
    {
    }
#pragma warning restore CS8618

    public ModifierOption(
        Guid modifierGroupId,
        string name,
        decimal additionalPrice,
        DateTimeOffset createdAtUtc,
        string? description = null,
        int displayOrder = 0,
        bool isDefault = false)
        : base(createdAtUtc)
    {
        ModifierGroupId = Guard.NotEmpty(modifierGroupId, "Modifier group");
        SetDetails(name, description, displayOrder);
        AdditionalPrice = Guard.NotNegativeAmount(additionalPrice, "Modifier price");
        IsDefault = isDefault;
        IsActive = true;
        IsAvailable = true;
    }

    public Guid ModifierGroupId { get; private set; }

    public string Name { get; private set; }

    public string? Description { get; private set; }

    public decimal AdditionalPrice { get; private set; }

    public int DisplayOrder { get; private set; }

    public bool IsDefault { get; private set; }

    public bool IsActive { get; private set; }

    public bool IsAvailable { get; private set; }

    public bool IsSelectable => IsActive && IsAvailable;

    public void UpdateDetails(string name, string? description, int displayOrder, DateTimeOffset updatedAtUtc)
    {
        SetDetails(name, description, displayOrder);
        MarkUpdated(updatedAtUtc);
    }

    public void UpdatePrice(decimal additionalPrice, DateTimeOffset updatedAtUtc)
    {
        AdditionalPrice = Guard.NotNegativeAmount(additionalPrice, "Modifier price");
        MarkUpdated(updatedAtUtc);
    }

    public void SetDefault(bool isDefault, DateTimeOffset updatedAtUtc)
    {
        IsDefault = isDefault;
        MarkUpdated(updatedAtUtc);
    }

    public void MarkAvailable(DateTimeOffset updatedAtUtc)
    {
        IsAvailable = true;
        MarkUpdated(updatedAtUtc);
    }

    public void MarkUnavailable(DateTimeOffset updatedAtUtc)
    {
        IsAvailable = false;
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

    [MemberNotNull(nameof(Name))]
    private void SetDetails(string name, string? description, int displayOrder)
    {
        Name = Guard.Required(name, "Modifier option name");
        Description = Guard.Optional(description);
        DisplayOrder = Guard.NotNegative(displayOrder, "Display order");
    }
}
