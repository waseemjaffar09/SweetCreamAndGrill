using SweetCreamAndGrill.Domain.Common;
using SweetCreamAndGrill.Domain.ValueObjects;

namespace SweetCreamAndGrill.Domain.Entities.Customers;

public sealed class CustomerAddress : AuditableEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private CustomerAddress()
    {
    }
#pragma warning restore CS8618

    public CustomerAddress(
        Guid customerId,
        Address address,
        DateTimeOffset createdAtUtc,
        string? addressLabel = null,
        string? deliveryInstructions = null,
        bool isDefault = false)
        : base(createdAtUtc)
    {
        ArgumentNullException.ThrowIfNull(address);

        CustomerId = Guard.NotEmpty(customerId, "Customer");
        Address = address;
        AddressLabel = Guard.Optional(addressLabel);
        DeliveryInstructions = Guard.Optional(deliveryInstructions);
        IsDefault = isDefault;
    }

    public Guid CustomerId { get; private set; }

    public string? AddressLabel { get; private set; }

    public Address Address { get; private set; }

    public string? DeliveryInstructions { get; private set; }

    public bool IsDefault { get; private set; }

    public void Update(Address address, string? addressLabel, string? deliveryInstructions, DateTimeOffset updatedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(address);

        Address = address;
        AddressLabel = Guard.Optional(addressLabel);
        DeliveryInstructions = Guard.Optional(deliveryInstructions);
        MarkUpdated(updatedAtUtc);
    }

    public void SetDefault(bool isDefault, DateTimeOffset updatedAtUtc)
    {
        IsDefault = isDefault;
        MarkUpdated(updatedAtUtc);
    }
}
