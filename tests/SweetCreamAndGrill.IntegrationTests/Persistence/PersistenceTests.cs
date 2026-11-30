using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SweetCreamAndGrill.Domain.Entities.Allergens;
using SweetCreamAndGrill.Domain.Entities.Customers;
using SweetCreamAndGrill.Domain.Entities.Customization;
using SweetCreamAndGrill.Domain.Entities.Menus;
using SweetCreamAndGrill.Domain.Entities.Orders;
using SweetCreamAndGrill.Domain.Entities.Payments;
using SweetCreamAndGrill.Domain.Entities.Restaurants;
using SweetCreamAndGrill.Domain.Enums;
using SweetCreamAndGrill.Domain.ValueObjects;

namespace SweetCreamAndGrill.IntegrationTests.Persistence;

[Collection(SqlServerCollection.Name)]
public sealed class PersistenceTests(SqlServerDatabaseFixture database, ITestOutputHelper output)
{
    private static readonly DateTimeOffset Now = TestCatalog.Now;

    // ---- Database and mapping -------------------------------------------------------------------

    [Fact]
    public async Task Migration_CreatesExpectedSchemasAndTables()
    {
        await using var context = database.CreateContext();

        var tables = await context.Database
            .SqlQueryRaw<string>("SELECT s.name + '.' + t.name AS [Value] FROM sys.tables t JOIN sys.schemas s ON s.schema_id = t.schema_id")
            .ToListAsync();
        var pending = await context.Database.GetPendingMigrationsAsync();

        Assert.Empty(pending);
        string[] expected =
        [
            "restaurant.Restaurants", "restaurant.RestaurantSettings", "restaurant.OpeningHours", "restaurant.SpecialOpeningHours",
            "menu.Menus", "menu.Categories", "menu.Products", "menu.ProductImages", "menu.ProductVariants",
            "customization.ModifierGroups", "customization.ModifierOptions", "customization.ProductModifierGroups",
            "allergens.Allergens", "allergens.ProductAllergens", "allergens.ModifierOptionAllergens",
            "customers.Customers", "customers.CustomerAddresses",
            "orders.Orders", "orders.OrderItems", "orders.OrderItemModifiers", "orders.OrderStatusHistory",
            "delivery.DeliveryZones", "delivery.DeliveryZonePostcodes", "delivery.DeliveryCharges",
            "payments.Payments", "payments.Refunds",
            "promotions.Offers", "promotions.Coupons", "promotions.OfferProducts"
        ];
        Assert.All(expected, table => Assert.Contains(table, tables));
    }

    [Fact]
    public async Task Restaurant_WithSettingsHoursAndAddress_RoundTrips()
    {
        var restaurant = new Restaurant("Sweet Cream & Grill", TestCatalog.UniqueSlug("scg"), Now, address: TestCatalog.SampleAddress());
        var settings = new RestaurantSettings(restaurant.Id, Now);
        var regular = OpeningHour.Open(restaurant.Id, DayOfWeek.Friday, new TimeOnly(17, 0), new TimeOnly(1, 30));
        var special = SpecialOpeningHour.Closed(restaurant.Id, new DateOnly(2026, 12, 25), "Christmas Day");

        await using (var context = database.CreateContext())
        {
            context.AddRange(restaurant, settings, regular, special);
            await context.SaveChangesAsync();
        }

        await using (var context = database.CreateContext())
        {
            var loaded = await context.Restaurants.SingleAsync(r => r.Id == restaurant.Id);
            var loadedSettings = await context.RestaurantSettings.SingleAsync(s => s.RestaurantId == restaurant.Id);
            var loadedHour = await context.OpeningHours.SingleAsync(h => h.Id == regular.Id);
            var loadedSpecial = await context.SpecialOpeningHours.SingleAsync(h => h.Id == special.Id);

            Assert.Equal(TestCatalog.SampleAddress(), loaded.Address);
            Assert.Equal("N17 9AB", loaded.Address!.Postcode);
            Assert.Equal(Now, loaded.CreatedAtUtc);
            Assert.Equal("GBP", loadedSettings.CurrencyCode);
            Assert.Equal("Europe/London", loadedSettings.TimeZoneId);
            Assert.Equal(new TimeOnly(17, 0), loadedHour.OpeningTime);
            Assert.Equal(new TimeOnly(1, 30), loadedHour.ClosingTime);
            Assert.True(loadedHour.EndsNextDay);
            Assert.Equal(new DateOnly(2026, 12, 25), loadedSpecial.Date);
            Assert.True(loadedSpecial.IsClosed);
        }
    }

    [Fact]
    public async Task DuplicateRestaurantSettings_IsRejected()
    {
        Guid restaurantId;
        Guid originalSettingsId;
        DateTimeOffset originalUpdatedAtUtc;

        // Arrange: committed in its own context (no ambient or outer transaction is used by the fixture).
        await using (var arrange = database.CreateContext())
        {
            arrange.Database.SetCommandTimeout(10);
            var restaurant = new Restaurant("Sweet Cream & Grill", TestCatalog.UniqueSlug("scg"), Now);
            var settings = new RestaurantSettings(restaurant.Id, Now);
            arrange.AddRange(restaurant, settings);
            output.WriteLine($"[Arrange] db={arrange.Database.GetDbConnection().Database} tx={arrange.Database.CurrentTransaction is not null} saving");
            await arrange.SaveChangesAsync();
            output.WriteLine("[Arrange] saved");

            restaurantId = restaurant.Id;
            originalSettingsId = settings.Id;
            originalUpdatedAtUtc = settings.UpdatedAtUtc;
        }

        // Act: a fresh context tracking only the duplicate, so only SQL Server's unique index can reject it.
        await using (var act = database.CreateContext())
        {
            act.Database.SetCommandTimeout(10);
            var duplicate = new RestaurantSettings(restaurantId, Now.AddMinutes(1));
            act.RestaurantSettings.Add(duplicate);

            Assert.NotEqual(originalSettingsId, duplicate.Id);
            Assert.Equal(EntityState.Added, act.Entry(duplicate).State);
            output.WriteLine($"[Act] db={act.Database.GetDbConnection().Database} state={act.Entry(duplicate).State} saving");

            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => act.SaveChangesAsync());
            output.WriteLine($"[Act] threw: {exception.InnerException?.Message}");
            var sqlException = Assert.IsType<SqlException>(exception.InnerException);
            Assert.Contains(sqlException.Number, new[] { 2601, 2627 });
        }

        // Verify: the original row survives unchanged.
        await using (var verify = database.CreateContext())
        {
            verify.Database.SetCommandTimeout(10);
            output.WriteLine("[Verify] querying");
            var stored = await verify.RestaurantSettings
                .AsNoTracking()
                .Where(s => s.RestaurantId == restaurantId)
                .ToListAsync();
            output.WriteLine($"[Verify] rows={stored.Count}");

            var single = Assert.Single(stored);
            Assert.Equal(originalSettingsId, single.Id);
            Assert.Equal(originalUpdatedAtUtc, single.UpdatedAtUtc);
        }
    }

    [Fact]
    public async Task MenuHierarchy_VariantsImagesAndModifierAssignments_RoundTrip()
    {
        Guid productId;
        Guid childId;

        await using (var context = database.CreateContext())
        {
            var catalog = await TestCatalog.CreateAsync(context);
            var child = new Category(catalog.Menu.Id, "Smash Burgers", TestCatalog.UniqueSlug("smash"), Now, parentCategoryId: catalog.Category.Id);
            var image = new ProductImage(catalog.Product.Id, "https://cdn.example.com/burger.jpg", "Burger", 0, true);
            var assignment = new ProductModifierGroup(catalog.Product.Id, catalog.Group, 1, 0, 3);
            context.AddRange(child, image, assignment);
            await context.SaveChangesAsync();
            productId = catalog.Product.Id;
            childId = child.Id;
        }

        await using (var context = database.CreateContext())
        {
            var product = await context.Products.SingleAsync(p => p.Id == productId);
            var child = await context.Categories.SingleAsync(c => c.Id == childId);

            Assert.Equal(8.50m, product.BasePrice);
            Assert.NotNull(child.ParentCategoryId);
            Assert.Single(await context.ProductVariants.Where(v => v.ProductId == productId).ToListAsync());
            Assert.Single(await context.ProductImages.Where(i => i.ProductId == productId).ToListAsync());
            var assignment = await context.ProductModifierGroups.SingleAsync(a => a.ProductId == productId);
            Assert.Equal(3, assignment.MaximumSelectionsOverride);
        }
    }

    [Fact]
    public async Task AllergenAssignments_RoundTripAndRejectDuplicates()
    {
        await using var context = database.CreateContext();
        var catalog = await TestCatalog.CreateAsync(context);
        var allergen = new Allergen("Milk", TestCatalog.UniqueSlug("MILK"));
        context.AddRange(
            allergen,
            new ProductAllergen(catalog.Product.Id, allergen.Id),
            new ModifierOptionAllergen(catalog.Option.Id, allergen.Id, mayContain: true));
        await context.SaveChangesAsync();

        Assert.True(await context.ModifierOptionAllergens.AnyAsync(a => a.ModifierOptionId == catalog.Option.Id && a.MayContain));

        context.Add(new ProductAllergen(catalog.Product.Id, allergen.Id));
        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task CustomerAddresses_RoundTrip()
    {
        var customer = new Customer("Jane", "Doe", "jane@example.com", Now, "07700900000", Guid.NewGuid());
        var address = new CustomerAddress(customer.Id, TestCatalog.SampleAddress(), Now, "Home", "Ring bell", true);

        await using (var context = database.CreateContext())
        {
            context.AddRange(customer, address);
            await context.SaveChangesAsync();
        }

        await using (var context = database.CreateContext())
        {
            var loaded = await context.CustomerAddresses.SingleAsync(a => a.CustomerId == customer.Id);
            Assert.Equal(TestCatalog.SampleAddress(), loaded.Address);
            Assert.True(loaded.IsDefault);
        }
    }

    // ---- Orders --------------------------------------------------------------------------------

    [Fact]
    public async Task GuestCollectionOrder_WithItemsModifiersAndHistory_RoundTrips()
    {
        Order order;

        await using (var context = database.CreateContext())
        {
            var catalog = await TestCatalog.CreateAsync(context);
            order = catalog.CreateCollectionOrder();
            order.AssignOrderNumber(TestCatalog.UniqueSlug("SCG"), Now.AddMinutes(2));
            order.Submit(Now.AddMinutes(3), "customer");
            context.Add(order);
            await context.SaveChangesAsync();
        }

        await using (var context = database.CreateContext())
        {
            var loaded = await context.Orders
                .Include(o => o.OrderItems).ThenInclude(i => i.OrderItemModifiers)
                .Include(o => o.OrderStatusHistory)
                .SingleAsync(o => o.Id == order.Id);

            Assert.Null(loaded.CustomerId);
            Assert.True(loaded.IsGuestOrder);
            Assert.Null(loaded.DeliveryAddress);
            Assert.Equal(OrderStatus.Pending, loaded.OrderStatus);
            var item = Assert.Single(loaded.OrderItems);
            Assert.Equal(11.25m, item.UnitPrice);
            Assert.Equal(2.40m, item.ModifierTotal);
            Assert.Equal(27.30m, item.TotalPrice);
            Assert.Equal("Double", item.VariantName);
            var modifier = Assert.Single(item.OrderItemModifiers);
            Assert.Equal("Extra cheese", modifier.ModifierOptionName);
            Assert.Equal(27.30m, loaded.Subtotal);
            Assert.Equal(27.30m, loaded.TotalAmount);
            Assert.Equal(2, loaded.OrderStatusHistory.Count);
        }
    }

    [Fact]
    public async Task DeliveryOrder_PersistsDeliveryAddressSnapshot()
    {
        var order = default(Order)!;

        await using (var context = database.CreateContext())
        {
            var catalog = await TestCatalog.CreateAsync(context);
            order = new Order(catalog.Restaurant.Id, OrderType.Delivery, "GBP", "Sam", "Smith", "sam@example.com", "07700900001", Now);
            order.AddItem(catalog.Product, null, 1, Now.AddMinutes(1));
            order.SetDeliveryDetails(TestCatalog.SampleAddress(), "Leave at door", Now.AddMinutes(1));
            order.SetDeliveryCharge(2.50m, Now.AddMinutes(1));
            context.Add(order);
            await context.SaveChangesAsync();
        }

        await using (var context = database.CreateContext())
        {
            var loaded = await context.Orders.SingleAsync(o => o.Id == order.Id);
            Assert.Equal(TestCatalog.SampleAddress(), loaded.DeliveryAddress);
            Assert.Equal(2.50m, loaded.DeliveryCharge);
            Assert.Equal(11.00m, loaded.TotalAmount);
        }
    }

    [Fact]
    public async Task OrderForRegisteredCustomer_RoundTrips()
    {
        await using var context = database.CreateContext();
        var catalog = await TestCatalog.CreateAsync(context);
        var customer = new Customer("Jane", "Doe", "jane@example.com", Now);
        context.Add(customer);
        var order = catalog.CreateCollectionOrder(customer.Id);
        context.Add(order);
        await context.SaveChangesAsync();

        Assert.True(await context.Orders.AnyAsync(o => o.CustomerId == customer.Id));
    }

    [Fact]
    public async Task HistoricalOrderSnapshots_AreUnaffectedByCatalogChanges()
    {
        Order order;
        TestCatalog catalog;

        await using (var context = database.CreateContext())
        {
            catalog = await TestCatalog.CreateAsync(context);
            order = catalog.CreateCollectionOrder();
            context.Add(order);
            await context.SaveChangesAsync();

            catalog.Variant.UpdatePrice(99.99m);
            catalog.Product.UpdatePrice(50.00m, Now.AddHours(1));
            catalog.Option.UpdateDetails("Renamed cheese", null, 0, Now.AddHours(1));
            catalog.Option.UpdatePrice(9.99m, Now.AddHours(1));
            await context.SaveChangesAsync();
        }

        await using (var context = database.CreateContext())
        {
            var item = await context.OrderItems.Include(i => i.OrderItemModifiers).SingleAsync(i => i.OrderId == order.Id);
            Assert.Equal(11.25m, item.UnitPrice);
            Assert.Equal("Classic Burger", item.ProductName);
            var modifier = Assert.Single(item.OrderItemModifiers);
            Assert.Equal("Extra cheese", modifier.ModifierOptionName);
            Assert.Equal(1.20m, modifier.AdditionalPrice);
            Assert.Equal(50.00m, (await context.Products.SingleAsync(p => p.Id == catalog.Product.Id)).BasePrice);
        }
    }

    [Fact]
    public async Task Payment_WithRefunds_RoundTrips()
    {
        Payment payment;

        await using (var context = database.CreateContext())
        {
            var catalog = await TestCatalog.CreateAsync(context);
            var order = catalog.CreateCollectionOrder();
            payment = new Payment(order.Id, PaymentMethod.Card, new Money(27.30m, "GBP"), Now, "Stripe");
            payment.MarkPaid(Now.AddMinutes(5), TestCatalog.UniqueSlug("pi"));
            var refund = payment.RequestRefund(5.00m, "Missing item", Now.AddMinutes(10));
            payment.CompleteRefund(refund.Id, TestCatalog.UniqueSlug("re"), Now.AddMinutes(11));
            context.AddRange(order, payment);
            await context.SaveChangesAsync();
        }

        await using (var context = database.CreateContext())
        {
            var loaded = await context.Payments.Include(p => p.Refunds).SingleAsync(p => p.Id == payment.Id);
            Assert.Equal(27.30m, loaded.Amount);
            Assert.Equal(PaymentStatus.PartiallyRefunded, loaded.PaymentStatus);
            Assert.Equal(5.00m, loaded.RefundedAmount);
            Assert.Equal(22.30m, loaded.RefundableAmount);
        }
    }

    // ---- Data integrity ------------------------------------------------------------------------

    [Fact]
    public async Task DuplicateProductModifierGroupAssignment_IsRejected()
    {
        await using var context = database.CreateContext();
        var catalog = await TestCatalog.CreateAsync(context);
        context.AddRange(
            new ProductModifierGroup(catalog.Product.Id, catalog.Group),
            new ProductModifierGroup(catalog.Product.Id, catalog.Group));

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task DuplicateProductSlugWithinCategory_IsRejected()
    {
        await using var context = database.CreateContext();
        var catalog = await TestCatalog.CreateAsync(context);
        context.Add(new Product(catalog.Category.Id, "Another", catalog.Product.Slug, 1m, Now));

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task SameProductSlugInDifferentCategories_IsAllowed()
    {
        await using var context = database.CreateContext();
        var catalog = await TestCatalog.CreateAsync(context);
        var other = new Category(catalog.Menu.Id, "Other", TestCatalog.UniqueSlug("other"), Now);
        context.AddRange(other, new Product(other.Id, "Same", catalog.Product.Slug, 1m, Now));

        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task InvalidForeignKey_IsRejected()
    {
        await using var context = database.CreateContext();
        context.Add(new Product(Guid.NewGuid(), "Orphan", TestCatalog.UniqueSlug("orphan"), 1m, Now));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        Assert.Contains("FOREIGN KEY", exception.InnerException!.Message);
    }

    [Fact]
    public async Task NegativeProductPrice_IsRejectedByCheckConstraint()
    {
        await using var context = database.CreateContext();
        var catalog = await TestCatalog.CreateAsync(context);

        var exception = await Assert.ThrowsAsync<SqlException>(() => context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE [menu].[Products] SET [BasePrice] = -1 WHERE [Id] = {catalog.Product.Id}"));
        Assert.Contains("CK_Products_BasePrice", exception.Message);
    }

    [Fact]
    public async Task DiscountAboveSubtotal_IsRejectedByCheckConstraint()
    {
        await using var context = database.CreateContext();
        var catalog = await TestCatalog.CreateAsync(context);
        var order = catalog.CreateCollectionOrder();
        context.Add(order);
        await context.SaveChangesAsync();

        var exception = await Assert.ThrowsAsync<SqlException>(() => context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE [orders].[Orders] SET [DiscountAmount] = [Subtotal] + 1 WHERE [Id] = {order.Id}"));
        Assert.Contains("CK_Orders_DiscountNotAboveSubtotal", exception.Message);
    }

    [Fact]
    public async Task MonetaryPrecision_IsPreserved()
    {
        await using var context = database.CreateContext();
        var catalog = await TestCatalog.CreateAsync(context);

        var stored = await context.Database
            .SqlQuery<decimal>($"SELECT [BasePrice] AS [Value] FROM [menu].[Products] WHERE [Id] = {catalog.Product.Id}")
            .SingleAsync();

        Assert.Equal(8.50m, stored);
    }

    [Fact]
    public async Task DeletingProductReferencedByOrder_IsRejected()
    {
        await using var context = database.CreateContext();
        var catalog = await TestCatalog.CreateAsync(context);
        context.Add(catalog.CreateCollectionOrder());
        await context.SaveChangesAsync();

        var exception = await Assert.ThrowsAsync<SqlException>(() => context.Database.ExecuteSqlInterpolatedAsync(
            $"DELETE FROM [menu].[Products] WHERE [Id] = {catalog.Product.Id}"));
        Assert.Contains("REFERENCE", exception.Message);
    }

    [Fact]
    public async Task DeletingModifierOptionReferencedByOrder_IsRejected()
    {
        await using var context = database.CreateContext();
        var catalog = await TestCatalog.CreateAsync(context);
        context.Add(catalog.CreateCollectionOrder());
        await context.SaveChangesAsync();

        await Assert.ThrowsAsync<SqlException>(() => context.Database.ExecuteSqlInterpolatedAsync(
            $"DELETE FROM [customization].[ModifierOptions] WHERE [Id] = {catalog.Option.Id}"));
    }

    [Fact]
    public async Task DeletingOrderWithPayments_IsRejected()
    {
        await using var context = database.CreateContext();
        var catalog = await TestCatalog.CreateAsync(context);
        var order = catalog.CreateCollectionOrder();
        context.AddRange(order, new Payment(order.Id, PaymentMethod.Cash, new Money(27.30m, "GBP"), Now));
        await context.SaveChangesAsync();

        await Assert.ThrowsAsync<SqlException>(() => context.Database.ExecuteSqlInterpolatedAsync(
            $"DELETE FROM [orders].[Orders] WHERE [Id] = {order.Id}"));
    }

    [Fact]
    public async Task DeletingCustomerWithOrders_IsRejected()
    {
        await using var context = database.CreateContext();
        var catalog = await TestCatalog.CreateAsync(context);
        var customer = new Customer("Jane", "Doe", "jane@example.com", Now);
        context.AddRange(customer, catalog.CreateCollectionOrder(customer.Id));
        await context.SaveChangesAsync();

        await Assert.ThrowsAsync<SqlException>(() => context.Database.ExecuteSqlInterpolatedAsync(
            $"DELETE FROM [customers].[Customers] WHERE [Id] = {customer.Id}"));
    }

    [Fact]
    public async Task ConcurrentProductUpdates_AreDetected()
    {
        Guid productId;
        await using (var setup = database.CreateContext())
        {
            productId = (await TestCatalog.CreateAsync(setup)).Product.Id;
        }

        await using var first = database.CreateContext();
        await using var second = database.CreateContext();
        var firstCopy = await first.Products.SingleAsync(p => p.Id == productId);
        var secondCopy = await second.Products.SingleAsync(p => p.Id == productId);

        firstCopy.UpdatePrice(9.00m, Now.AddMinutes(1));
        await first.SaveChangesAsync();

        secondCopy.UpdatePrice(9.50m, Now.AddMinutes(2));
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
    }

    [Fact]
    public async Task ConcurrentOrderStatusChanges_AreDetected()
    {
        Guid orderId;
        await using (var setup = database.CreateContext())
        {
            var catalog = await TestCatalog.CreateAsync(setup);
            var order = catalog.CreateCollectionOrder();
            order.AssignOrderNumber(TestCatalog.UniqueSlug("SCG"), Now.AddMinutes(2));
            order.Submit(Now.AddMinutes(3));
            setup.Add(order);
            await setup.SaveChangesAsync();
            orderId = order.Id;
        }

        await using var first = database.CreateContext();
        await using var second = database.CreateContext();
        var firstCopy = await first.Orders.Include(o => o.OrderStatusHistory).SingleAsync(o => o.Id == orderId);
        var secondCopy = await second.Orders.Include(o => o.OrderStatusHistory).SingleAsync(o => o.Id == orderId);

        firstCopy.Accept(Now.AddMinutes(4));
        await first.SaveChangesAsync();

        secondCopy.Reject("Too busy", Now.AddMinutes(4));
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
    }
}
