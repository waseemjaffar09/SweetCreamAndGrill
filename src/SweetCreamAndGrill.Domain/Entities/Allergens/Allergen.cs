using SweetCreamAndGrill.Domain.Common;

namespace SweetCreamAndGrill.Domain.Entities.Allergens;

/// <summary>
/// Allergen reference record. Allergen data is maintained and verified by authorised restaurant
/// staff; it is never inferred from product names.
/// </summary>
public sealed class Allergen : BaseEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private Allergen()
    {
    }
#pragma warning restore CS8618

    public Allergen(string name, string code, string? description = null)
    {
        Name = Guard.Required(name, "Allergen name");
        Code = Guard.Required(code, "Allergen code").ToUpperInvariant();
        Description = Guard.Optional(description);
        IsActive = true;
    }

    public string Name { get; private set; }

    public string Code { get; private set; }

    public string? Description { get; private set; }

    public bool IsActive { get; private set; }

    public void UpdateDetails(string name, string code, string? description)
    {
        Name = Guard.Required(name, "Allergen name");
        Code = Guard.Required(code, "Allergen code").ToUpperInvariant();
        Description = Guard.Optional(description);
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;
}
