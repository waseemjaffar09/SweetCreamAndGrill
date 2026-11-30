using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Customers;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Customers;

internal sealed class CustomerAddressConfiguration : IEntityTypeConfiguration<CustomerAddress>
{
    public void Configure(EntityTypeBuilder<CustomerAddress> builder)
    {
        builder.ToTable("CustomerAddresses", Schemas.Customers);
        builder.ConfigureId();
        builder.ConfigureAuditing();

        builder.Property(a => a.AddressLabel).HasMaxLength(ColumnLengths.Label);
        builder.Property(a => a.DeliveryInstructions).HasMaxLength(ColumnLengths.SpecialInstructions);
        builder.ComplexProperty(a => a.Address, a => a.ConfigureAddress());

        builder.HasOne<Customer>()
            .WithMany()
            .HasForeignKey(a => a.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(a => a.CustomerId);
    }
}
