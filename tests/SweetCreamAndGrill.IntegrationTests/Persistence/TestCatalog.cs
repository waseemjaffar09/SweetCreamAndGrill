using SweetCreamAndGrill.Domain.Entities.Customization;
using SweetCreamAndGrill.Domain.Entities.Menus;
using SweetCreamAndGrill.Domain.Entities.Orders;
using SweetCreamAndGrill.Domain.Entities.Restaurants;
using SweetCreamAndGrill.Domain.Enums;
using SweetCreamAndGrill.Domain.ValueObjects;
using SweetCreamAndGrill.Infrastructure.Persistence;

namespace SweetCreamAndGrill.IntegrationTests.Persistence;

/// <summary>Builds isolated test data graphs. Each call uses unique slugs so tests never collide.</summary>
internal sealed class TestCatalog
{
    public static readonly DateTimeOffset Now = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    public required Restaurant Restaurant { get; init; }
    public required Menu Menu { get; init; }
    public required Category Category { get; init; }
    public required Product Product { get; init; }
    public required ProductVariant Variant { get; init; }
    public required ModifierGroup Group { get; init; }
    public required ModifierOption Option { get; init; }

    public static string UniqueSlug(string prefix) => $"{prefix}-{Guid.NewGuid():N}";

    public static Address SampleAddress() => new("1 High Road", "Flat 2", "London", "Greater London", "n17 9ab", "gb");

    public static async Task<TestCatalog> CreateAsync(ApplicationDbContext context)
    {
        var restaurant = new Restaurant("Sweet Cream & Grill", UniqueSlug("scg"), Now, address: SampleAddress());
        var menu = new Menu(restaurant.Id, "Hot Food", UniqueSlug("hot"), Now);
        var category = new Category(menu.Id, "Burgers", UniqueSlug("burgers"), Now);
        var product = new Product(category.Id, "Classic Burger", UniqueSlug("classic"), 8.50m, Now);
        var variant = new ProductVariant(product.Id, "Double", 11.25m);
        var group = new ModifierGroup(restaurant.Id, "Extras", ModifierSelectionType.Multiple, 0, 5, Now);
        var option = new ModifierOption(group.Id, "Extra cheese", 1.20m, Now);

        context.AddRange(restaurant, menu, category, product, variant, group, option);
        await context.SaveChangesAsync();

        return new TestCatalog
        {
            Restaurant = restaurant,
            Menu = menu,
            Category = category,
            Product = product,
            Variant = variant,
            Group = group,
            Option = option
        };
    }

    public Order CreateCollectionOrder(Guid? customerId = null)
    {
        var order = new Order(Restaurant.Id, OrderType.Collection, "GBP", "Jane", "Doe", "jane@example.com", "07700900000", Now, customerId);
        order.AddItem(Product, Variant, 2, Now.AddMinutes(1), [new SelectedModifier(Group, Option, 2)], "No onions");
        return order;
    }
}
