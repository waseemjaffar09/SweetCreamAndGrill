using SweetCreamAndGrill.Domain.Common;

namespace SweetCreamAndGrill.Domain.Entities.Allergens;

/// <summary>
/// Allergen declared for a product. <see cref="MayContain"/> indicates a cross-contamination risk
/// rather than a direct ingredient.
/// </summary>
public sealed class ProductAllergen : BaseEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private ProductAllergen()
    {
    }
#pragma warning restore CS8618

    public ProductAllergen(Guid productId, Guid allergenId, bool mayContain = false)
    {
        ProductId = Guard.NotEmpty(productId, "Product");
        AllergenId = Guard.NotEmpty(allergenId, "Allergen");
        MayContain = mayContain;
    }

    public Guid ProductId { get; private set; }

    public Guid AllergenId { get; private set; }

    public bool MayContain { get; private set; }

    public void SetMayContain(bool mayContain) => MayContain = mayContain;
}
