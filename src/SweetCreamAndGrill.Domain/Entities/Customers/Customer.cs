using System.Diagnostics.CodeAnalysis;
using SweetCreamAndGrill.Domain.Common;
using SweetCreamAndGrill.Domain.Exceptions;

namespace SweetCreamAndGrill.Domain.Entities.Customers;

/// <summary>
/// Customer profile. <see cref="IdentityUserId"/> links a registered account and is an independent
/// identifier; the Domain does not reference ASP.NET Core Identity types.
/// </summary>
public sealed class Customer : AuditableEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private Customer()
    {
    }
#pragma warning restore CS8618

    public Customer(
        string firstName,
        string lastName,
        string email,
        DateTimeOffset createdAtUtc,
        string? phoneNumber = null,
        Guid? identityUserId = null)
        : base(createdAtUtc)
    {
        SetContactDetails(firstName, lastName, email, phoneNumber);

        if (identityUserId is { } id)
        {
            IdentityUserId = Guard.NotEmpty(id, "Identity user");
        }

        IsActive = true;
    }

    public Guid? IdentityUserId { get; private set; }

    public string FirstName { get; private set; }

    public string LastName { get; private set; }

    public string Email { get; private set; }

    public string? PhoneNumber { get; private set; }

    public bool IsActive { get; private set; }

    public bool IsRegistered => IdentityUserId is not null;

    public void UpdateContactDetails(
        string firstName,
        string lastName,
        string email,
        string? phoneNumber,
        DateTimeOffset updatedAtUtc)
    {
        SetContactDetails(firstName, lastName, email, phoneNumber);
        MarkUpdated(updatedAtUtc);
    }

    public void LinkIdentityUser(Guid identityUserId, DateTimeOffset updatedAtUtc)
    {
        if (IdentityUserId is not null && IdentityUserId != identityUserId)
        {
            throw new DomainException("Customer is already linked to a different user account.");
        }

        IdentityUserId = Guard.NotEmpty(identityUserId, "Identity user");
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

    [MemberNotNull(nameof(FirstName), nameof(LastName), nameof(Email))]
    private void SetContactDetails(string firstName, string lastName, string email, string? phoneNumber)
    {
        FirstName = Guard.Required(firstName, "First name");
        LastName = Guard.Required(lastName, "Last name");
        Email = Guard.Email(email, "Email");
        PhoneNumber = Guard.Optional(phoneNumber);
    }
}
