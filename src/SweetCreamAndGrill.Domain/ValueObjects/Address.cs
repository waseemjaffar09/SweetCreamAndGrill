using SweetCreamAndGrill.Domain.Common;

namespace SweetCreamAndGrill.Domain.ValueObjects;

/// <summary>
/// Immutable postal address. Designed for UK addresses without preventing international use.
/// </summary>
public sealed record Address
{
    public Address(
        string addressLine1,
        string? addressLine2,
        string city,
        string? county,
        string postcode,
        string countryCode)
    {
        AddressLine1 = Guard.Required(addressLine1, "Address line 1");
        AddressLine2 = Guard.Optional(addressLine2);
        City = Guard.Required(city, "City");
        County = Guard.Optional(county);
        CountryCode = Guard.CountryCode(countryCode);
        Postcode = CountryCode == "GB" ? UkPostcode.Parse(postcode)?.Full ?? throw new Exceptions.DomainException("Enter a full UK postcode.") : NormalizePostcode(Guard.Required(postcode, "Postcode"));
    }

    public string AddressLine1 { get; }

    public string? AddressLine2 { get; }

    public string City { get; }

    public string? County { get; }

    public string Postcode { get; }

    public string CountryCode { get; }

    private static string NormalizePostcode(string postcode) =>
        string.Join(' ', postcode.ToUpperInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));
}
