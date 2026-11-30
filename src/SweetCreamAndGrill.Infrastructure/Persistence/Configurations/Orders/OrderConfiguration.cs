using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Customers;
using SweetCreamAndGrill.Domain.Entities.Orders;
using SweetCreamAndGrill.Domain.Entities.Restaurants;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Orders;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders", Schemas.Orders, t =>
        {
            t.HasCheckConstraint("CK_Orders_OrderType", "[OrderType] IN (1, 2)");
            t.HasCheckConstraint("CK_Orders_OrderStatus", "[OrderStatus] BETWEEN 1 AND 10");
            t.HasCheckConstraint(
                "CK_Orders_Amounts",
                "[Subtotal] >= 0 AND [DiscountAmount] >= 0 AND [DeliveryCharge] >= 0 AND [TaxAmount] >= 0 AND [TotalAmount] >= 0");
            t.HasCheckConstraint("CK_Orders_DiscountNotAboveSubtotal", "[DiscountAmount] <= [Subtotal]");
            t.HasCheckConstraint("CK_Orders_CollectionHasNoDeliveryCharge", "[OrderType] <> 1 OR [DeliveryCharge] = 0");
        });
        builder.ConfigureId();
        builder.ConfigureAuditing();
        builder.ConfigureRowVersion();

        builder.Property(o => o.OrderNumber).HasMaxLength(ColumnLengths.OrderNumber).IsUnicode(false);
        builder.Property(o => o.CurrencyCode).IsCurrencyCode();
        builder.Property(o => o.CustomerFirstName).IsRequired().HasMaxLength(ColumnLengths.Name);
        builder.Property(o => o.CustomerLastName).IsRequired().HasMaxLength(ColumnLengths.Name);
        builder.Property(o => o.CustomerEmail).IsRequired().HasMaxLength(ColumnLengths.Email);
        builder.Property(o => o.CustomerPhoneNumber).IsRequired().HasMaxLength(ColumnLengths.PhoneNumber);
        builder.Property(o => o.DeliveryInstructions).HasMaxLength(ColumnLengths.SpecialInstructions);
        builder.Property(o => o.CustomerNotes).HasMaxLength(ColumnLengths.Notes);
        builder.Property(o => o.CancellationReason).HasMaxLength(ColumnLengths.ShortText);
        builder.Property(o => o.Subtotal).IsMoney();
        builder.Property(o => o.DiscountAmount).IsMoney();
        builder.Property(o => o.DeliveryCharge).IsMoney();
        builder.Property(o => o.TaxAmount).IsMoney();
        builder.Property(o => o.TotalAmount).IsMoney();

        // Historical snapshot of the delivery address; null for collection orders.
        builder.ComplexProperty(o => o.DeliveryAddress, a => a.ConfigureAddress("Delivery"));

        builder.Ignore(o => o.IsGuestOrder);
        builder.Ignore(o => o.IsTerminal);
        builder.Ignore(o => o.Total);

        builder.HasOne<Restaurant>()
            .WithMany()
            .HasForeignKey(o => o.RestaurantId)
            .OnDelete(DeleteBehavior.Restrict);

        // Guest orders have no customer; deleting a customer must not delete order history.
        builder.HasOne<Customer>()
            .WithMany()
            .HasForeignKey(o => o.CustomerId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(o => o.OrderItems)
            .WithOne()
            .HasForeignKey(i => i.OrderId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(o => o.OrderItems).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(o => o.OrderStatusHistory)
            .WithOne()
            .HasForeignKey(h => h.OrderId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(o => o.OrderStatusHistory).UsePropertyAccessMode(PropertyAccessMode.Field);

        // Draft orders have no number yet, so uniqueness only applies to assigned numbers.
        builder.HasIndex(o => new { o.RestaurantId, o.OrderNumber })
            .IsUnique()
            .HasFilter("[OrderNumber] IS NOT NULL");
        builder.HasIndex(o => new { o.RestaurantId, o.CreatedAtUtc });
        builder.HasIndex(o => new { o.RestaurantId, o.OrderStatus, o.CreatedAtUtc });
        builder.HasIndex(o => new { o.CustomerId, o.CreatedAtUtc });
    }
}
