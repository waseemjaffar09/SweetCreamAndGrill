using SweetCreamAndGrill.Domain.Entities.Customization;
using SweetCreamAndGrill.Domain.Entities.Menus;
using SweetCreamAndGrill.Domain.Entities.Orders;
using SweetCreamAndGrill.Domain.Enums;
using SweetCreamAndGrill.Domain.Exceptions;
using SweetCreamAndGrill.Domain.ValueObjects;

namespace SweetCreamAndGrill.UnitTests.Domain;

public class OrderTests
{
    private static readonly Guid RestaurantId = Guid.NewGuid();

    private static readonly Address DeliveryAddress =
        new("1 High Road", null, "London", null, "n1 1aa", "GB");

    private static Order CreateOrder(OrderType orderType = OrderType.Collection, Guid? customerId = null) =>
        new(RestaurantId, orderType, "GBP", "Jane", "Smith", "jane@example.com", "07700900123", TestData.Now, customerId);

    private static Product CreateProduct(decimal price = 8.50m) =>
        new(Guid.NewGuid(), "Classic Burger", "classic-burger", price, TestData.Now);

    private static (ModifierGroup Group, ModifierOption Cheese, ModifierOption Bacon) CreateToppings()
    {
        var group = new ModifierGroup(RestaurantId, "Extra toppings", ModifierSelectionType.Multiple, 0, 5, TestData.Now);
        var cheese = new ModifierOption(group.Id, "Extra cheese", 1.00m, TestData.Now);
        var bacon = new ModifierOption(group.Id, "Bacon", 1.50m, TestData.Now);
        return (group, cheese, bacon);
    }

    private static Order CreateSubmittableOrder(OrderType orderType = OrderType.Collection)
    {
        var order = CreateOrder(orderType);
        order.AddItem(CreateProduct(), null, 1, TestData.Later(1));
        order.AssignOrderNumber("SCG-0001", TestData.Later(1));

        if (orderType == OrderType.Delivery)
        {
            order.SetDeliveryDetails(DeliveryAddress, null, TestData.Later(1));
        }

        return order;
    }

    [Fact]
    public void Constructor_CreatesDraftOrderWithInitialHistory()
    {
        var order = CreateOrder();

        Assert.Equal(OrderStatus.Draft, order.OrderStatus);
        Assert.Equal("GBP", order.CurrencyCode);
        Assert.Empty(order.OrderItems);
        Assert.Equal(0m, order.TotalAmount);
        var history = Assert.Single(order.OrderStatusHistory);
        Assert.Null(history.PreviousStatus);
        Assert.Equal(OrderStatus.Draft, history.NewStatus);
    }

    [Fact]
    public void AddItem_SimpleProduct_UsesProductBasePrice()
    {
        var order = CreateOrder();

        var item = order.AddItem(CreateProduct(8.50m), null, 1, TestData.Later(1));

        Assert.Equal("Classic Burger", item.ProductName);
        Assert.Equal(8.50m, item.UnitPrice);
        Assert.Equal(0m, item.ModifierTotal);
        Assert.Equal(8.50m, item.TotalPrice);
        Assert.Equal(8.50m, order.Subtotal);
    }

    [Fact]
    public void AddItem_WithModifiers_AddsModifierPricesTimesQuantity()
    {
        var order = CreateOrder();
        var (group, cheese, bacon) = CreateToppings();
        SelectedModifier[] modifiers = [new(group, cheese, 2), new(group, bacon)];

        var item = order.AddItem(CreateProduct(8.50m), null, 1, TestData.Later(1), modifiers);

        Assert.Equal(3.50m, item.ModifierTotal);
        Assert.Equal(12.00m, item.TotalPrice);
        Assert.Equal(2, item.OrderItemModifiers.Count);
        Assert.Contains(item.OrderItemModifiers, m => m.ModifierOptionName == "Extra cheese" && m.AdditionalPrice == 1.00m && m.Quantity == 2);
    }

    [Fact]
    public void AddItem_WithVariant_VariantPriceReplacesBasePrice()
    {
        var order = CreateOrder();
        var pizza = new Product(Guid.NewGuid(), "Margherita", "margherita", 9.00m, TestData.Now);
        var large = new ProductVariant(pizza.Id, "12 inch", 12.99m);

        var item = order.AddItem(pizza, large, 1, TestData.Later(1));

        Assert.Equal(12.99m, item.UnitPrice);
        Assert.Equal("12 inch", item.VariantName);
        Assert.Equal(large.Id, item.ProductVariantId);
        Assert.Equal(12.99m, item.TotalPrice);
    }

    [Fact]
    public void AddItem_WithVariantOfAnotherProduct_ThrowsDomainException()
    {
        var order = CreateOrder();
        var variant = new ProductVariant(Guid.NewGuid(), "Large", 5m);

        Assert.Throws<DomainException>(() => order.AddItem(CreateProduct(), variant, 1, TestData.Later(1)));
    }

    [Fact]
    public void AddItem_WithMultipleQuantity_MultipliesUnitAndModifierPrice()
    {
        var order = CreateOrder();
        var (group, cheese, _) = CreateToppings();

        var item = order.AddItem(CreateProduct(8.50m), null, 3, TestData.Later(1), [new SelectedModifier(group, cheese)]);

        Assert.Equal(28.50m, item.TotalPrice);
        Assert.Equal(28.50m, order.Subtotal);
    }

    [Fact]
    public void Totals_DeliveryOrder_CalculatesSubtotalMinusDiscountPlusDeliveryCharge()
    {
        var order = CreateOrder(OrderType.Delivery);
        order.AddItem(CreateProduct(8.50m), null, 2, TestData.Later(1));
        order.AddItem(CreateProduct(4.25m), null, 1, TestData.Later(1));

        order.ApplyDiscount(3.00m, TestData.Later(2));
        order.SetDeliveryCharge(2.50m, TestData.Later(2));

        Assert.Equal(21.25m, order.Subtotal);
        Assert.Equal(3.00m, order.DiscountAmount);
        Assert.Equal(2.50m, order.DeliveryCharge);
        Assert.Equal(20.75m, order.TotalAmount);
    }

    [Fact]
    public void SetIncludedTaxAmount_TaxInclusivePricing_DoesNotChangeTotal()
    {
        var order = CreateOrder();
        order.AddItem(CreateProduct(12.00m), null, 1, TestData.Later(1));

        order.SetIncludedTaxAmount(2.00m, TestData.Later(2));

        Assert.Equal(2.00m, order.TaxAmount);
        Assert.Equal(12.00m, order.TotalAmount);
    }

    [Fact]
    public void SetIncludedTaxAmount_GreaterThanTotal_ThrowsDomainException()
    {
        var order = CreateOrder();
        order.AddItem(CreateProduct(5.00m), null, 1, TestData.Later(1));

        Assert.Throws<DomainException>(() => order.SetIncludedTaxAmount(5.01m, TestData.Later(2)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AddItem_WithZeroOrNegativeQuantity_ThrowsDomainException(int quantity)
    {
        var order = CreateOrder();

        Assert.Throws<DomainException>(() => order.AddItem(CreateProduct(), null, quantity, TestData.Later(1)));
        Assert.Empty(order.OrderItems);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void AddItem_WithZeroOrNegativeModifierQuantity_ThrowsDomainException(int quantity)
    {
        var order = CreateOrder();
        var (group, cheese, _) = CreateToppings();

        Assert.Throws<DomainException>(() =>
            order.AddItem(CreateProduct(), null, 1, TestData.Later(1), [new SelectedModifier(group, cheese, quantity)]));
    }

    [Fact]
    public void UpdateItemQuantity_WithZero_ThrowsDomainException()
    {
        var order = CreateOrder();
        var item = order.AddItem(CreateProduct(), null, 1, TestData.Later(1));

        Assert.Throws<DomainException>(() => order.UpdateItemQuantity(item.Id, 0, TestData.Later(2)));
        Assert.Equal(1, item.Quantity);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(8.51)]
    public void ApplyDiscount_NegativeOrExceedingSubtotal_ThrowsDomainException(decimal discount)
    {
        var order = CreateOrder();
        order.AddItem(CreateProduct(8.50m), null, 1, TestData.Later(1));

        Assert.Throws<DomainException>(() => order.ApplyDiscount(discount, TestData.Later(2)));
        Assert.Equal(0m, order.DiscountAmount);
    }

    [Fact]
    public void RemoveItem_WhenDiscountWouldExceedSubtotal_ThrowsDomainException()
    {
        var order = CreateOrder();
        var item = order.AddItem(CreateProduct(8.50m), null, 1, TestData.Later(1));
        order.ApplyDiscount(5m, TestData.Later(2));

        Assert.Throws<DomainException>(() => order.RemoveItem(item.Id, TestData.Later(3)));
        Assert.Single(order.OrderItems);
    }

    [Fact]
    public void Submit_EmptyOrder_ThrowsDomainException()
    {
        var order = CreateOrder();
        order.AssignOrderNumber("SCG-0001", TestData.Later(1));

        Assert.Throws<DomainException>(() => order.Submit(TestData.Later(2)));
        Assert.Equal(OrderStatus.Draft, order.OrderStatus);
    }

    [Fact]
    public void Submit_DeliveryOrderWithoutAddress_ThrowsDomainException()
    {
        var order = CreateOrder(OrderType.Delivery);
        order.AddItem(CreateProduct(), null, 1, TestData.Later(1));
        order.AssignOrderNumber("SCG-0001", TestData.Later(1));

        Assert.Throws<DomainException>(() => order.Submit(TestData.Later(2)));
    }

    [Fact]
    public void SetDeliveryCharge_OnCollectionOrder_ThrowsDomainException()
    {
        var order = CreateOrder(OrderType.Collection);
        order.AddItem(CreateProduct(), null, 1, TestData.Later(1));

        Assert.Throws<DomainException>(() => order.SetDeliveryCharge(2.50m, TestData.Later(2)));
        Assert.Equal(0m, order.DeliveryCharge);
    }

    [Fact]
    public void SetDeliveryDetails_OnCollectionOrder_ThrowsDomainException()
    {
        var order = CreateOrder(OrderType.Collection);

        Assert.Throws<DomainException>(() => order.SetDeliveryDetails(DeliveryAddress, null, TestData.Later(1)));
    }

    [Fact]
    public void GuestOrder_WithContactDetails_CanBeSubmitted()
    {
        var order = CreateSubmittableOrder();

        order.Submit(TestData.Later(2));

        Assert.True(order.IsGuestOrder);
        Assert.Null(order.CustomerId);
        Assert.Equal("jane@example.com", order.CustomerEmail);
        Assert.Equal(OrderStatus.Pending, order.OrderStatus);
    }

    [Theory]
    [InlineData("", "Smith", "jane@example.com", "07700900123")]
    [InlineData("Jane", "Smith", "not-an-email", "07700900123")]
    [InlineData("Jane", "Smith", "jane@example.com", " ")]
    public void Constructor_GuestOrderWithMissingContactDetails_ThrowsDomainException(
        string firstName, string lastName, string email, string phone)
    {
        Assert.Throws<DomainException>(() =>
            new Order(RestaurantId, OrderType.Collection, "GBP", firstName, lastName, email, phone, TestData.Now));
    }

    [Fact]
    public void RegisteredCustomerOrder_IsNotGuestOrder()
    {
        var customerId = Guid.NewGuid();

        var order = CreateOrder(customerId: customerId);

        Assert.False(order.IsGuestOrder);
        Assert.Equal(customerId, order.CustomerId);
    }

    [Fact]
    public void StatusTransitions_CollectionOrder_FollowsValidPathToCompleted()
    {
        var order = CreateSubmittableOrder(OrderType.Collection);

        order.Submit(TestData.Later(2));
        order.Accept(TestData.Later(3), TestData.Later(30));
        order.StartPreparation(TestData.Later(4));
        order.MarkReadyForCollection(TestData.Later(20));
        order.Complete(TestData.Later(25));

        Assert.Equal(OrderStatus.Completed, order.OrderStatus);
        Assert.Equal(TestData.Later(30), order.EstimatedFulfillmentAtUtc);
        Assert.True(order.IsTerminal);
    }

    [Fact]
    public void StatusTransitions_DeliveryOrder_FollowsValidPathToCompleted()
    {
        var order = CreateSubmittableOrder(OrderType.Delivery);

        order.Submit(TestData.Later(2));
        order.Accept(TestData.Later(3));
        order.StartPreparation(TestData.Later(4));
        order.MarkOutForDelivery(TestData.Later(20));
        order.Complete(TestData.Later(40));

        Assert.Equal(OrderStatus.Completed, order.OrderStatus);
    }

    [Fact]
    public void StatusTransitions_InvalidTransitions_ThrowDomainException()
    {
        var collection = CreateSubmittableOrder(OrderType.Collection);
        Assert.Throws<DomainException>(() => collection.Accept(TestData.Later(2)));

        collection.Submit(TestData.Later(2));
        Assert.Throws<DomainException>(() => collection.StartPreparation(TestData.Later(3)));
        Assert.Throws<DomainException>(() => collection.Complete(TestData.Later(3)));

        collection.Accept(TestData.Later(3));
        collection.StartPreparation(TestData.Later(4));
        Assert.Throws<DomainException>(() => collection.MarkOutForDelivery(TestData.Later(5)));
        Assert.Throws<DomainException>(() => collection.Cancel("Too late", TestData.Later(5)));
        Assert.Equal(OrderStatus.Preparing, collection.OrderStatus);
    }

    [Fact]
    public void Reject_PendingOrder_IsTerminalAndRecordsReason()
    {
        var order = CreateSubmittableOrder();
        order.Submit(TestData.Later(2));

        order.Reject("Kitchen closed", TestData.Later(3), "staff-1");

        Assert.Equal(OrderStatus.Rejected, order.OrderStatus);
        Assert.Equal("Kitchen closed", order.CancellationReason);
        Assert.Throws<DomainException>(() => order.Accept(TestData.Later(4)));
    }

    [Fact]
    public void StatusChanges_CreateHistoryEntries()
    {
        var order = CreateSubmittableOrder();

        order.Submit(TestData.Later(2), "customer");
        order.Accept(TestData.Later(3), changedBy: "staff-1");
        order.Cancel("Customer request", TestData.Later(4), "staff-1");

        var history = order.OrderStatusHistory.ToList();
        Assert.Equal(4, history.Count);
        Assert.Equal(OrderStatus.Draft, history[1].PreviousStatus);
        Assert.Equal(OrderStatus.Pending, history[1].NewStatus);
        Assert.Equal("customer", history[1].ChangedBy);
        Assert.Equal(OrderStatus.Accepted, history[2].NewStatus);
        Assert.Equal(OrderStatus.Cancelled, history[3].NewStatus);
        Assert.Equal("Customer request", history[3].Notes);
        Assert.Equal(TestData.Later(4), history[3].ChangedAtUtc);
    }

    [Fact]
    public void CompletedOrder_CannotBeModifiedOrTransitioned()
    {
        var order = CreateSubmittableOrder();
        order.Submit(TestData.Later(2));
        order.Accept(TestData.Later(3));
        order.StartPreparation(TestData.Later(4));
        order.MarkReadyForCollection(TestData.Later(5));
        order.Complete(TestData.Later(6));

        Assert.Throws<DomainException>(() => order.AddItem(CreateProduct(), null, 1, TestData.Later(7)));
        Assert.Throws<DomainException>(() => order.ApplyDiscount(1m, TestData.Later(7)));
        Assert.Throws<DomainException>(() => order.Cancel("Late", TestData.Later(7)));
        Assert.Equal(6, order.OrderStatusHistory.Count);
    }

    [Fact]
    public void SubmittedOrder_ItemsCannotBeChanged()
    {
        var order = CreateSubmittableOrder();
        order.Submit(TestData.Later(2));

        Assert.Throws<DomainException>(() => order.AddItem(CreateProduct(), null, 1, TestData.Later(3)));
    }

    [Fact]
    public void AddItem_UnavailableProduct_ThrowsDomainException()
    {
        var order = CreateOrder();
        var product = CreateProduct();
        product.MarkUnavailable(TestData.Later(1));

        Assert.Throws<DomainException>(() => order.AddItem(product, null, 1, TestData.Later(2)));
    }

    [Fact]
    public void OrderItem_KeepsPriceSnapshotWhenMenuPriceChanges()
    {
        var order = CreateOrder();
        var product = CreateProduct(8.50m);
        var item = order.AddItem(product, null, 1, TestData.Later(1));

        product.UpdatePrice(10.00m, TestData.Later(2));

        Assert.Equal(8.50m, item.UnitPrice);
        Assert.Equal(8.50m, order.TotalAmount);
    }
}
