using SweetCreamAndGrill.Domain.Common;

namespace SweetCreamAndGrill.Domain.Entities.Allergens;

/// <summary>
/// Allergen declared for a modifier option (e.g. a topping or sauce).
/// </summary>
public sealed class ModifierOptionAllergen : BaseEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private ModifierOptionAllergen()
    {
    }
#pragma warning restore CS8618

    public ModifierOptionAllergen(Guid modifierOptionId, Guid allergenId, bool mayContain = false)
    {
        ModifierOptionId = Guard.NotEmpty(modifierOptionId, "Modifier option");
        AllergenId = Guard.NotEmpty(allergenId, "Allergen");
        MayContain = mayContain;
    }

    public Guid ModifierOptionId { get; private set; }

    public Guid AllergenId { get; private set; }

    public bool MayContain { get; private set; }

    public void SetMayContain(bool mayContain) => MayContain = mayContain;
}
