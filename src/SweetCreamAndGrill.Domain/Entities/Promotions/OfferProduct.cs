using SweetCreamAndGrill.Domain.Common;

namespace SweetCreamAndGrill.Domain.Entities.Promotions;

/// <summary>
/// Links a product-discount <see cref="Offer"/> to an eligible product.
/// </summary>
public sealed class OfferProduct : BaseEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private OfferProduct()
    {
    }
#pragma warning restore CS8618

    public OfferProduct(Guid offerId, Guid productId)
    {
        OfferId = Guard.NotEmpty(offerId, "Offer");
        ProductId = Guard.NotEmpty(productId, "Product");
    }

    public Guid OfferId { get; private set; }

    public Guid ProductId { get; private set; }
}
