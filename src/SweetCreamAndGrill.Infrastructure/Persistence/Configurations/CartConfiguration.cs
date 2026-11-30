using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Cart;
using SweetCreamAndGrill.Domain.Entities.Customers;
using SweetCreamAndGrill.Domain.Entities.Customization;
using SweetCreamAndGrill.Domain.Entities.Menus;
using SweetCreamAndGrill.Domain.Entities.Promotions;
using SweetCreamAndGrill.Domain.Entities.Restaurants;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations;

internal sealed class CartConfiguration : IEntityTypeConfiguration<Cart>, IEntityTypeConfiguration<CartItem>, IEntityTypeConfiguration<CartItemModifier>, IEntityTypeConfiguration<CartCoupon>
{
    public void Configure(EntityTypeBuilder<Cart> b)
    {
        b.ToTable("Carts","cart",t => t.HasCheckConstraint("CK_Carts_Owner","([CustomerId] IS NULL OR [GuestTokenHash] IS NULL) AND ([Status] IN (3,4) OR [CustomerId] IS NOT NULL OR [GuestTokenHash] IS NOT NULL)"));
        b.ConfigureId(); b.ConfigureAuditing(); b.Property(c => c.Version).IsRowVersion(); b.Property(c => c.CurrencyCode).IsCurrencyCode(); b.Property(c => c.QuotedDiscount).IsMoney();
        b.Property(c => c.GuestTokenHash).HasMaxLength(64).IsUnicode(false);
        b.Property(c => c.DeliveryPostcode).HasMaxLength(8).IsUnicode(false);
        b.Property(c => c.AcceptedDeliveryTerms).HasMaxLength(64).IsUnicode(false);
        b.HasIndex(c => c.GuestTokenHash).IsUnique().HasFilter("[GuestTokenHash] IS NOT NULL");
        b.HasIndex(c => new { c.RestaurantId,c.CustomerId }).IsUnique().HasFilter("[CustomerId] IS NOT NULL AND [Status] = 1");
        b.HasIndex(c => new { c.Status,c.ExpiresAtUtc });
        b.HasOne<Restaurant>().WithMany().HasForeignKey(c => c.RestaurantId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Customer>().WithMany().HasForeignKey(c => c.CustomerId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(c => c.Items).WithOne().HasForeignKey(i => i.CartId); b.HasMany(c => c.Coupons).WithOne().HasForeignKey(i => i.CartId);
    }
    public void Configure(EntityTypeBuilder<CartItem> b)
    {
        b.ToTable("CartItems","cart",t => t.HasCheckConstraint("CK_CartItems_Quantity","[Quantity] > 0")); b.ConfigureId(); b.ConfigureAuditing();
        b.Property(i => i.LastQuotedUnitPrice).IsMoney(); b.Property(i => i.LastQuotedModifierTotal).IsMoney(); b.Property(i => i.SpecialInstructions).HasMaxLength(1000);
        b.HasOne<Product>().WithMany().HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict); b.HasOne<ProductVariant>().WithMany().HasForeignKey(i => i.ProductVariantId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(i => i.Modifiers).WithOne().HasForeignKey(m => m.CartItemId);
    }
    public void Configure(EntityTypeBuilder<CartItemModifier> b)
    {
        b.ToTable("CartItemModifiers","cart"); b.ConfigureId(); b.Property(m => m.LastQuotedAdditionalPrice).IsMoney(); b.HasIndex(m => new { m.CartItemId,m.ModifierOptionId }).IsUnique();
        b.HasOne<ModifierGroup>().WithMany().HasForeignKey(m => m.ModifierGroupId).OnDelete(DeleteBehavior.Restrict); b.HasOne<ModifierOption>().WithMany().HasForeignKey(m => m.ModifierOptionId).OnDelete(DeleteBehavior.Restrict);
    }
    public void Configure(EntityTypeBuilder<CartCoupon> b)
    {
        b.ToTable("CartCoupons","cart"); b.ConfigureId(); b.HasIndex(c => c.CartId).IsUnique(); b.HasOne<Coupon>().WithMany().HasForeignKey(c => c.CouponId).OnDelete(DeleteBehavior.Restrict);
    }
}