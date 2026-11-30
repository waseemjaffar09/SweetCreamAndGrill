using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Customers;
using SweetCreamAndGrill.Infrastructure.Identity;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Customers;

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers", Schemas.Customers);
        builder.ConfigureId();
        builder.ConfigureAuditing();

        builder.Property(c => c.FirstName).IsRequired().HasMaxLength(ColumnLengths.Name);
        builder.Property(c => c.LastName).IsRequired().HasMaxLength(ColumnLengths.Name);
        builder.Property(c => c.Email).IsRequired().HasMaxLength(ColumnLengths.Email);
        builder.Property(c => c.PhoneNumber).HasMaxLength(ColumnLengths.PhoneNumber);

        builder.HasOne<ApplicationUser>().WithOne().HasForeignKey<Customer>(c => c.IdentityUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(c => c.IdentityUserId).IsUnique().HasFilter("[IdentityUserId] IS NOT NULL");
        builder.HasIndex(c => c.Email);
        builder.HasIndex(c => c.PhoneNumber);
    }
}
