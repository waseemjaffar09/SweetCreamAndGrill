using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Orders;
using Basket = SweetCreamAndGrill.Domain.Entities.Cart.Cart;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Checkout;

internal sealed class CheckoutReceipt
{
    public Guid OrderId { get; init; }
    public Guid CartId { get; init; }
    public bool Released { get; set; }
    public bool CouponReserved { get; set; }
    public required string Owner { get; init; }
    public required string KeyHash { get; init; }
    public required string RequestHash { get; init; }
    public string? GuestAccessHash { get; set; }
    public DateTimeOffset? GuestExpires { get; init; }
    public Guid? OfferId { get; init; }
    public Guid? CouponId { get; init; }
    public Guid? ZoneId { get; init; }
    public string? OfferName { get; init; }
    public string? DiscountType { get; init; }
    public string? CouponCode { get; init; }
    public string? ZoneName { get; init; }
    public required string MerchantJson { get; init; }
}

internal sealed class ReceiptConfiguration : IEntityTypeConfiguration<CheckoutReceipt>
{
    public void Configure(EntityTypeBuilder<CheckoutReceipt> b)
    {
        b.ToTable("CheckoutReceipts",Schemas.Orders); b.HasKey(x => x.OrderId);
        b.HasOne<Order>().WithOne().HasForeignKey<CheckoutReceipt>(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Basket>().WithMany().HasForeignKey(x => x.CartId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.CartId).IsUnique().HasFilter("[Released] = 0");
        b.HasIndex(x => new { x.CartId,x.KeyHash }).IsUnique();
        b.Property(x => x.Owner).HasMaxLength(64).IsUnicode(false);
        b.Property(x => x.KeyHash).HasMaxLength(64).IsUnicode(false);
        b.Property(x => x.RequestHash).HasMaxLength(64).IsUnicode(false);
        b.Property(x => x.GuestAccessHash).HasMaxLength(64).IsUnicode(false);
        b.HasIndex(x => x.GuestAccessHash).IsUnique().HasFilter("[GuestAccessHash] IS NOT NULL");
        b.Property(x => x.OfferName).HasMaxLength(200); b.Property(x => x.ZoneName).HasMaxLength(200);
        b.Property(x => x.CouponCode).HasMaxLength(100); b.Property(x => x.DiscountType).HasMaxLength(32);
    }
}