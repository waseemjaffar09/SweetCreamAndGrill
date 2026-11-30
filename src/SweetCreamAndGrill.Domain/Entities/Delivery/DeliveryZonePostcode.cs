using SweetCreamAndGrill.Domain.Common;

namespace SweetCreamAndGrill.Domain.Entities.Delivery;

/// <summary>
/// UK postcode area, district or sector covered by a delivery zone (e.g. "SW1A", "SW1A 1").
/// Patterns are stored normalised (upper case, single spaces). Matching is performed by a future
/// Application-layer service.
/// </summary>
public sealed class DeliveryZonePostcode : BaseEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private DeliveryZonePostcode()
    {
    }
#pragma warning restore CS8618

    public DeliveryZonePostcode(Guid deliveryZoneId, string postcodePattern)
    {
        DeliveryZoneId = Guard.NotEmpty(deliveryZoneId, "Delivery zone");
        PostcodePattern = Normalize(postcodePattern);
        IsActive = true;
    }

    public Guid DeliveryZoneId { get; private set; }

    public string PostcodePattern { get; private set; }

    public bool IsActive { get; private set; }

    public void UpdatePattern(string postcodePattern) => PostcodePattern = Normalize(postcodePattern);

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    private static string Normalize(string postcodePattern) =>
        ValueObjects.UkPostcode.Normalize(postcodePattern,ValueObjects.UkPostcode.TypeOf(Guard.Required(postcodePattern,"Postcode pattern").Trim().ToUpperInvariant()))
        ?? ValueObjects.UkPostcode.Parse(postcodePattern)?.Full ?? throw new Exceptions.DomainException("Invalid UK coverage pattern.");
}
