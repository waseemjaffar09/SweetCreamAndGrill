using SweetCreamAndGrill.Domain.Entities.Menus;
using SweetCreamAndGrill.Domain.Exceptions;

namespace SweetCreamAndGrill.UnitTests.Domain;

public class ProductTests
{
    private static Product CreateProduct(decimal price = 8.50m) =>
        new(Guid.NewGuid(), "Classic Burger", "classic-burger", price, TestData.Now);

    [Fact]
    public void Constructor_WithValidValues_CreatesActiveAvailableProduct()
    {
        var categoryId = Guid.NewGuid();

        var product = new Product(categoryId, "  Classic Burger ", "classic-burger", 8.50m, TestData.Now, "Beef patty");

        Assert.Equal(categoryId, product.CategoryId);
        Assert.Equal("Classic Burger", product.Name);
        Assert.Equal(8.50m, product.BasePrice);
        Assert.True(product.IsActive);
        Assert.True(product.IsAvailable);
        Assert.False(product.IsFeatured);
        Assert.False(product.IsArchived);
        Assert.True(product.IsOrderable);
        Assert.Equal(TestData.Now, product.CreatedAtUtc);
    }

    [Fact]
    public void Constructor_WithNegativePrice_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => CreateProduct(-0.01m));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Classic Burger")]
    [InlineData("classic--burger")]
    public void Constructor_WithInvalidSlug_ThrowsDomainException(string slug)
    {
        Assert.Throws<DomainException>(() => new Product(Guid.NewGuid(), "Burger", slug, 1m, TestData.Now));
    }

    [Fact]
    public void UpdatePrice_WithValidPrice_UpdatesPriceAndTimestamp()
    {
        var product = CreateProduct();

        product.UpdatePrice(9.99m, TestData.Later(5));

        Assert.Equal(9.99m, product.BasePrice);
        Assert.Equal(TestData.Later(5), product.UpdatedAtUtc);
    }

    [Fact]
    public void UpdatePrice_WithNegativePrice_ThrowsAndKeepsPrice()
    {
        var product = CreateProduct();

        Assert.Throws<DomainException>(() => product.UpdatePrice(-1m, TestData.Later(5)));
        Assert.Equal(8.50m, product.BasePrice);
    }

    [Fact]
    public void MarkUnavailable_ThenAvailable_TogglesAvailabilityWithoutDeactivating()
    {
        var product = CreateProduct();

        product.MarkUnavailable(TestData.Later(1));

        Assert.False(product.IsAvailable);
        Assert.True(product.IsActive);
        Assert.False(product.IsOrderable);

        product.MarkAvailable(TestData.Later(2));

        Assert.True(product.IsAvailable);
        Assert.True(product.IsOrderable);
    }

    [Fact]
    public void Deactivate_HidesProductButKeepsAvailability()
    {
        var product = CreateProduct();

        product.Deactivate(TestData.Later(1));

        Assert.False(product.IsActive);
        Assert.True(product.IsAvailable);
        Assert.False(product.IsOrderable);
    }

    [Fact]
    public void Archive_DeactivatesUnfeaturesAndBlocksFurtherChanges()
    {
        var product = CreateProduct();
        product.SetFeatured(true, TestData.Later(1));

        product.Archive(TestData.Later(2));

        Assert.True(product.IsArchived);
        Assert.False(product.IsActive);
        Assert.False(product.IsFeatured);
        Assert.False(product.IsOrderable);
        Assert.Throws<DomainException>(() => product.Activate(TestData.Later(3)));
        Assert.Throws<DomainException>(() => product.UpdatePrice(10m, TestData.Later(3)));
    }

    [Fact]
    public void ProductVariant_WithNegativePrice_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new ProductVariant(Guid.NewGuid(), "Large", -2m));
    }

    [Fact]
    public void Category_CannotBeItsOwnParent()
    {
        var category = new Category(Guid.NewGuid(), "Burgers", "burgers", TestData.Now);

        Assert.Throws<DomainException>(() => category.MoveToParent(category.Id, TestData.Later(1)));
    }
}
