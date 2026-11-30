using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SweetCreamAndGrill.Domain.Entities.Allergens;
using SweetCreamAndGrill.Domain.Entities.Customers;
using SweetCreamAndGrill.Domain.Entities.Customization;
using SweetCreamAndGrill.Domain.Entities.Delivery;
using SweetCreamAndGrill.Domain.Entities.Menus;
using SweetCreamAndGrill.Domain.Entities.Orders;
using SweetCreamAndGrill.Domain.Entities.Payments;
using SweetCreamAndGrill.Domain.Entities.Promotions;
using SweetCreamAndGrill.Domain.Entities.Restaurants;
using SweetCreamAndGrill.Infrastructure.Identity;

namespace SweetCreamAndGrill.Infrastructure.Persistence;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>(options)
{
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    // Restaurant
    public DbSet<Restaurant> Restaurants => Set<Restaurant>();
    public DbSet<RestaurantSettings> RestaurantSettings => Set<RestaurantSettings>();
    public DbSet<OpeningHour> OpeningHours => Set<OpeningHour>();
    public DbSet<SpecialOpeningHour> SpecialOpeningHours => Set<SpecialOpeningHour>();

    // Menu
    public DbSet<Menu> Menus => Set<Menu>();
    public DbSet<MenuAvailabilitySchedule> MenuAvailabilitySchedules => Set<MenuAvailabilitySchedule>();
    public DbSet<ProductAvailabilitySchedule> ProductAvailabilitySchedules => Set<ProductAvailabilitySchedule>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();

    // Customization
    public DbSet<ModifierGroup> ModifierGroups => Set<ModifierGroup>();
    public DbSet<ModifierOption> ModifierOptions => Set<ModifierOption>();
    public DbSet<ProductModifierGroup> ProductModifierGroups => Set<ProductModifierGroup>();

    // Allergens
    public DbSet<Allergen> Allergens => Set<Allergen>();
    public DbSet<ProductAllergen> ProductAllergens => Set<ProductAllergen>();
    public DbSet<ModifierOptionAllergen> ModifierOptionAllergens => Set<ModifierOptionAllergen>();

    // Customers
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerAddress> CustomerAddresses => Set<CustomerAddress>();

    // Orders
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderItemModifier> OrderItemModifiers => Set<OrderItemModifier>();
    public DbSet<OrderStatusHistory> OrderStatusHistory => Set<OrderStatusHistory>();

    // Delivery
    public DbSet<DeliveryZone> DeliveryZones => Set<DeliveryZone>();
    public DbSet<DeliveryZonePostcode> DeliveryZonePostcodes => Set<DeliveryZonePostcode>();
    public DbSet<DeliveryCharge> DeliveryCharges => Set<DeliveryCharge>();

    // Payments
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Refund> Refunds => Set<Refund>();

    // Promotions
    public DbSet<Offer> Offers => Set<Offer>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<OfferProduct> OfferProducts => Set<OfferProduct>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasSequence<long>("CheckoutOrderNumber",Schemas.Orders);
        const string schema = "identity";
        var users = modelBuilder.Entity<ApplicationUser>();
        users.ToTable("Users", schema);
        users.Property(u => u.FirstName).HasMaxLength(200);
        users.Property(u => u.LastName).HasMaxLength(200);
        users.Property(u => u.Email).IsRequired();
        users.Property(u => u.NormalizedEmail).IsRequired();
        users.HasIndex(u => u.NormalizedEmail).IsUnique();
        modelBuilder.Entity<ApplicationRole>().ToTable("Roles", schema);
        modelBuilder.Entity<IdentityUserRole<Guid>>().ToTable("UserRoles", schema);
        modelBuilder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims", schema);
        modelBuilder.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaims", schema);
        modelBuilder.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogins", schema);
        modelBuilder.Entity<IdentityUserToken<Guid>>().ToTable("UserTokens", schema);
        var tokens = modelBuilder.Entity<RefreshToken>();
        tokens.ToTable("RefreshTokens", schema);
        tokens.Property(t => t.TokenHash).IsUnicode(false).HasMaxLength(64);
        tokens.Property(t => t.RevocationReason).HasMaxLength(100);
        tokens.Property(t => t.Version).IsRowVersion();
        tokens.HasIndex(t => t.TokenHash).IsUnique();
        tokens.HasIndex(t => t.ExpiresAtUtc);
        tokens.HasIndex(t => t.SessionId);
        tokens.HasIndex(t => t.TokenFamilyId);
        tokens.HasOne<ApplicationUser>().WithMany().HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
