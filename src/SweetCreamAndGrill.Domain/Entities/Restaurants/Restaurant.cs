using System.Diagnostics.CodeAnalysis;
using SweetCreamAndGrill.Domain.Common;
using SweetCreamAndGrill.Domain.ValueObjects;

namespace SweetCreamAndGrill.Domain.Entities.Restaurants;

public sealed class Restaurant : AuditableEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private Restaurant()
    {
    }
#pragma warning restore CS8618

    public Restaurant(
        string name,
        string slug,
        DateTimeOffset createdAtUtc,
        string? description = null,
        string? email = null,
        string? phoneNumber = null,
        Address? address = null)
        : base(createdAtUtc)
    {
        SetDetails(name, slug, description, email, phoneNumber, address);
        IsActive = true;
    }

    public string Name { get; private set; }

    public string Slug { get; private set; }

    public string? Description { get; private set; }

    public string? Email { get; private set; }

    public string? PhoneNumber { get; private set; }

    public Address? Address { get; private set; }

    public string? LogoUrl { get; private set; }

    public string? BannerImageUrl { get; private set; }

    public bool IsActive { get; private set; }

    public void UpdateDetails(
        string name,
        string slug,
        string? description,
        string? email,
        string? phoneNumber,
        Address? address,
        DateTimeOffset updatedAtUtc)
    {
        SetDetails(name, slug, description, email, phoneNumber, address);
        MarkUpdated(updatedAtUtc);
    }

    public void UpdateBranding(string? logoUrl, string? bannerImageUrl, DateTimeOffset updatedAtUtc)
    {
        LogoUrl = Guard.Optional(logoUrl);
        BannerImageUrl = Guard.Optional(bannerImageUrl);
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
    private void SetDetails(
        string name,
        string slug,
        string? description,
        string? email,
        string? phoneNumber,
        Address? address)
    {
        Name = Guard.Required(name, "Restaurant name");
        Slug = Guard.Slug(slug);
        Description = Guard.Optional(description);
        Email = Guard.OptionalEmail(email, "Restaurant email");
        PhoneNumber = Guard.Optional(phoneNumber);
        Address = address;
    }
}
