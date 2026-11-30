using System.Diagnostics.CodeAnalysis;
using SweetCreamAndGrill.Domain.Common;
using SweetCreamAndGrill.Domain.Entities.Menus;
using SweetCreamAndGrill.Domain.Enums;
using SweetCreamAndGrill.Domain.Exceptions;
using SweetCreamAndGrill.Domain.ValueObjects;

namespace SweetCreamAndGrill.Domain.Entities.Orders;

/// <summary>
/// Order aggregate root. Protects order-level invariants: item pricing, totals, delivery rules and
/// fulfilment status transitions. Menu prices are treated as tax-inclusive:
/// <c>TotalAmount = Subtotal - DiscountAmount + DeliveryCharge</c>; <see cref="TaxAmount"/> is the tax
/// component already included in the total and is never added on top.
/// </summary>
public sealed class Order : AuditableEntity
{
    /// <summary>Materialization constructor for persistence frameworks.</summary>
#pragma warning disable CS8618
    private Order()
    {
    }
#pragma warning restore CS8618

    private static readonly Dictionary<OrderStatus, OrderStatus[]> AllowedTransitions = new()
    {
        [OrderStatus.Draft] = [OrderStatus.Pending,OrderStatus.AwaitingPayment],
        [OrderStatus.AwaitingPayment] = [OrderStatus.Pending,OrderStatus.Cancelled],
        [OrderStatus.Pending] = [OrderStatus.Accepted, OrderStatus.Rejected, OrderStatus.Cancelled],
        [OrderStatus.Accepted] = [OrderStatus.Preparing, OrderStatus.Cancelled],
        [OrderStatus.Preparing] = [OrderStatus.ReadyForCollection, OrderStatus.OutForDelivery],
        [OrderStatus.ReadyForCollection] = [OrderStatus.Completed],
        [OrderStatus.OutForDelivery] = [OrderStatus.Completed]
    };

    private readonly List<OrderItem> _orderItems = [];
    private readonly List<OrderStatusHistory> _orderStatusHistory = [];

    public Order(
        Guid restaurantId,
        OrderType orderType,
        string currencyCode,
        string customerFirstName,
        string customerLastName,
        string customerEmail,
        string customerPhoneNumber,
        DateTimeOffset createdAtUtc,
        Guid? customerId = null,
        string? changedBy = null)
        : base(createdAtUtc)
    {
        RestaurantId = Guard.NotEmpty(restaurantId, "Restaurant");
        OrderType = Guard.DefinedEnum(orderType, "Order type");
        CurrencyCode = Guard.CurrencyCode(currencyCode);

        if (customerId is { } id)
        {
            CustomerId = Guard.NotEmpty(id, "Customer");
        }

        SetCustomerContact(customerFirstName, customerLastName, customerEmail, customerPhoneNumber);

        OrderStatus = OrderStatus.Draft;
        _orderStatusHistory.Add(new OrderStatusHistory(Id, null, OrderStatus.Draft, createdAtUtc, changedBy, null));
    }

    public Guid RestaurantId { get; private set; }

    public Guid? CustomerId { get; private set; }

    public string? OrderNumber { get; private set; }

    public OrderType OrderType { get; private set; }

    public OrderStatus OrderStatus { get; private set; }

    public string CurrencyCode { get; private set; }

    public string CustomerFirstName { get; private set; }

    public string CustomerLastName { get; private set; }

    public string CustomerEmail { get; private set; }

    public string CustomerPhoneNumber { get; private set; }

    public Address? DeliveryAddress { get; private set; }

    public string? DeliveryInstructions { get; private set; }

    public string? CustomerNotes { get; private set; }

    public decimal Subtotal { get; private set; }

    public decimal DiscountAmount { get; private set; }

    public decimal DeliveryCharge { get; private set; }

    public decimal TaxAmount { get; private set; }

    public decimal TotalAmount { get; private set; }

    public DateTimeOffset? RequestedFulfillmentAtUtc { get; private set; }

    public DateTimeOffset? EstimatedFulfillmentAtUtc { get; private set; }

    public string? CancellationReason { get; private set; }
    public Guid? CancellationRequestedBy { get; private set; }
    public void RequestUnpaidCancellation(string reason,Guid actor,DateTimeOffset now)
    {
        if(OrderStatus!=OrderStatus.AwaitingPayment)throw new DomainException("Not awaiting payment.");
        CancellationRequestedBy=Guard.NotEmpty(actor,"Operator");CancellationReason=Guard.Required(reason,"Cancellation reason");MarkUpdated(now);
    }

    public IReadOnlyCollection<OrderItem> OrderItems => _orderItems.AsReadOnly();

    public IReadOnlyCollection<OrderStatusHistory> OrderStatusHistory => _orderStatusHistory.AsReadOnly();

    public bool IsGuestOrder => CustomerId is null;

    public bool IsTerminal => OrderStatus is OrderStatus.Completed or OrderStatus.Cancelled or OrderStatus.Rejected;

    public Money Total => new(TotalAmount, CurrencyCode);

    // ---- Draft editing -------------------------------------------------------------------------

    public void AssignOrderNumber(string orderNumber, DateTimeOffset updatedAtUtc)
    {
        EnsureDraft();

        if (OrderNumber is not null)
        {
            throw new DomainException("An order number has already been assigned.");
        }

        OrderNumber = Guard.Required(orderNumber, "Order number");
        MarkUpdated(updatedAtUtc);
    }

    public void UpdateCustomerContact(
        string firstName,
        string lastName,
        string email,
        string phoneNumber,
        DateTimeOffset updatedAtUtc)
    {
        EnsureDraft();
        SetCustomerContact(firstName, lastName, email, phoneNumber);
        MarkUpdated(updatedAtUtc);
    }

    public void SetDeliveryDetails(Address deliveryAddress, string? deliveryInstructions, DateTimeOffset updatedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(deliveryAddress);
        EnsureDraft();

        if (OrderType != OrderType.Delivery)
        {
            throw new DomainException("A delivery address can only be set on delivery orders.");
        }

        DeliveryAddress = deliveryAddress;
        DeliveryInstructions = Guard.Optional(deliveryInstructions);
        MarkUpdated(updatedAtUtc);
    }

    public void SetCustomerNotes(string? customerNotes, DateTimeOffset updatedAtUtc)
    {
        EnsureDraft();
        CustomerNotes = Guard.Optional(customerNotes);
        MarkUpdated(updatedAtUtc);
    }

    /// <summary>
    /// Sets a scheduled fulfilment time, or clears it for ASAP orders.
    /// Opening-hours and scheduling-window validation is performed by the Application layer.
    /// </summary>
    public void SetRequestedFulfillmentTime(DateTimeOffset? requestedFulfillmentAtUtc, DateTimeOffset updatedAtUtc)
    {
        EnsureDraft();

        if (requestedFulfillmentAtUtc is { } requested)
        {
            Guard.Utc(requested, "Requested fulfilment time");

            if (requested <= updatedAtUtc)
            {
                throw new DomainException("Requested fulfilment time must be in the future.");
            }
        }

        RequestedFulfillmentAtUtc = requestedFulfillmentAtUtc;
        MarkUpdated(updatedAtUtc);
    }

    /// <summary>
    /// Adds a product line. Prices are taken from the supplied domain entities, never from the caller.
    /// Validation that the selected modifier groups are assigned to the product (and their selection
    /// counts) is performed by the Application layer using <c>ProductModifierGroup</c>.
    /// </summary>
    public OrderItem AddItem(
        Product product,
        ProductVariant? variant,
        int quantity,
        DateTimeOffset updatedAtUtc,
        IEnumerable<SelectedModifier>? modifiers = null,
        string? specialInstructions = null)
    {
        EnsureDraft();

        var item = OrderItem.Create(Id, product, variant, quantity, modifiers, specialInstructions);
        _orderItems.Add(item);
        RecalculateTotals();
        MarkUpdated(updatedAtUtc);
        return item;
    }

    public void UpdateItemQuantity(Guid orderItemId, int quantity, DateTimeOffset updatedAtUtc)
    {
        EnsureDraft();

        var item = GetItem(orderItemId);
        var newItemTotal = item.CalculateTotalPrice(quantity);
        EnsureDiscountWithinSubtotal(Subtotal - item.TotalPrice + newItemTotal);

        item.SetQuantity(quantity);
        RecalculateTotals();
        MarkUpdated(updatedAtUtc);
    }

    public void RemoveItem(Guid orderItemId, DateTimeOffset updatedAtUtc)
    {
        EnsureDraft();

        var item = GetItem(orderItemId);
        EnsureDiscountWithinSubtotal(Subtotal - item.TotalPrice);

        _orderItems.Remove(item);
        RecalculateTotals();
        MarkUpdated(updatedAtUtc);
    }

    /// <summary>
    /// Applies a discount amount calculated by the promotions logic. The amount cannot exceed the subtotal.
    /// </summary>
    public void ApplyDiscount(decimal discountAmount, DateTimeOffset updatedAtUtc)
    {
        EnsureDraft();

        var amount = Guard.NotNegativeAmount(discountAmount, "Discount amount");
        EnsureDiscountWithinSubtotal(Subtotal, amount);

        DiscountAmount = amount;
        RecalculateTotals();
        MarkUpdated(updatedAtUtc);
    }

    public void SetDeliveryCharge(decimal deliveryCharge, DateTimeOffset updatedAtUtc)
    {
        EnsureDraft();

        var amount = Guard.NotNegativeAmount(deliveryCharge, "Delivery charge");

        if (OrderType == OrderType.Collection && amount > 0)
        {
            throw new DomainException("Collection orders cannot incur a delivery charge.");
        }

        DeliveryCharge = amount;
        RecalculateTotals();
        MarkUpdated(updatedAtUtc);
    }

    /// <summary>
    /// Records the tax component already included in <see cref="TotalAmount"/> (tax-inclusive pricing).
    /// Does not change the total. Any later pricing change resets the tax amount so it must be recalculated.
    /// </summary>
    public void SetIncludedTaxAmount(decimal taxAmount, DateTimeOffset updatedAtUtc)
    {
        EnsureDraft();

        var amount = Guard.NotNegativeAmount(taxAmount, "Tax amount");

        if (amount > TotalAmount)
        {
            throw new DomainException("Included tax cannot exceed the order total.");
        }

        TaxAmount = amount;
        MarkUpdated(updatedAtUtc);
    }

    // ---- Status transitions --------------------------------------------------------------------

    public bool CanTransitionTo(OrderStatus newStatus)
    {
        if (!AllowedTransitions.TryGetValue(OrderStatus, out var allowed) || !allowed.Contains(newStatus))
        {
            return false;
        }

        return newStatus switch
        {
            OrderStatus.ReadyForCollection => OrderType == OrderType.Collection,
            OrderStatus.OutForDelivery => OrderType == OrderType.Delivery,
            _ => true
        };
    }

    public void Submit(DateTimeOffset changedAtUtc, string? changedBy = null,bool awaitPayment = false)
    {
        EnsureDraft();

        if (_orderItems.Count == 0)
        {
            throw new DomainException("An order must contain at least one item before submission.");
        }

        if (OrderNumber is null)
        {
            throw new DomainException("An order number must be assigned before submission.");
        }

        if (OrderType == OrderType.Delivery && DeliveryAddress is null)
        {
            throw new DomainException("Delivery orders require a delivery address.");
        }

        TransitionTo(awaitPayment ? OrderStatus.AwaitingPayment : OrderStatus.Pending, changedAtUtc, changedBy, null);
    }
    public void ConfirmPayment(DateTimeOffset now)
    {
        if (OrderStatus != OrderStatus.AwaitingPayment) throw new DomainException("Order is not awaiting payment.");
        TransitionTo(OrderStatus.Pending,now,"Stripe",null);
    }

    public void SetSubmissionEstimate(DateTimeOffset estimate, DateTimeOffset now)
    {
        EnsureDraft();
        EstimatedFulfillmentAtUtc = Guard.Utc(estimate,"Estimated fulfilment time");
        MarkUpdated(now);
    }

    public long TrackingVersion { get; private set; }
    public long AdvanceTrackingVersion(DateTimeOffset now) { MarkUpdated(now); return ++TrackingVersion; }
    public void Accept(DateTimeOffset changedAtUtc, DateTimeOffset? estimatedFulfillmentAtUtc = null, string? changedBy = null,string? message = null)
    {
        if (estimatedFulfillmentAtUtc is { } estimated)
        {
            Guard.Utc(estimated, "Estimated fulfilment time");
        }

        TransitionTo(OrderStatus.Accepted, changedAtUtc, changedBy, message);
        EstimatedFulfillmentAtUtc = estimatedFulfillmentAtUtc;
    }

    public void Reject(string reason, DateTimeOffset changedAtUtc, string? changedBy = null)
    {
        var rejectionReason = Guard.Required(reason, "Rejection reason");
        TransitionTo(OrderStatus.Rejected, changedAtUtc, changedBy, rejectionReason);
        CancellationReason = rejectionReason;
    }

    public void StartPreparation(DateTimeOffset changedAtUtc, string? changedBy = null) =>
        TransitionTo(OrderStatus.Preparing, changedAtUtc, changedBy, null);

    public void MarkReadyForCollection(DateTimeOffset changedAtUtc, string? changedBy = null)
    {
        if (OrderType != OrderType.Collection)
        {
            throw new DomainException("Only collection orders can be marked ready for collection.");
        }

        TransitionTo(OrderStatus.ReadyForCollection, changedAtUtc, changedBy, null);
    }

    public void MarkOutForDelivery(DateTimeOffset changedAtUtc, string? changedBy = null,DateTimeOffset? estimate = null)
    {
        if (OrderType != OrderType.Delivery)
        {
            throw new DomainException("Only delivery orders can be marked out for delivery.");
        }

        TransitionTo(OrderStatus.OutForDelivery, changedAtUtc, changedBy, null);
        if (estimate.HasValue) EstimatedFulfillmentAtUtc=Guard.Utc(estimate.Value,"Delivery estimate");
    }

    public void Complete(DateTimeOffset changedAtUtc, string? changedBy = null) =>
        TransitionTo(OrderStatus.Completed, changedAtUtc, changedBy, null);

    public void Cancel(string reason, DateTimeOffset changedAtUtc, string? changedBy = null)
    {
        var cancellationReason = Guard.Required(reason, "Cancellation reason");
        TransitionTo(OrderStatus.Cancelled, changedAtUtc, changedBy, cancellationReason);
        CancellationReason = cancellationReason;
    }

    // ---- Internals -----------------------------------------------------------------------------

    private void TransitionTo(OrderStatus newStatus, DateTimeOffset changedAtUtc, string? changedBy, string? notes)
    {
        Guard.Utc(changedAtUtc, "Status change timestamp");

        if (changedAtUtc < UpdatedAtUtc)
        {
            throw new DomainException("Status change timestamp cannot precede the last order update.");
        }

        if (!CanTransitionTo(newStatus))
        {
            throw new DomainException($"Order cannot change status from {OrderStatus} to {newStatus}.");
        }

        var previousStatus = OrderStatus;
        OrderStatus = newStatus;
        _orderStatusHistory.Add(new OrderStatusHistory(Id, previousStatus, newStatus, changedAtUtc, changedBy, notes));
        MarkUpdated(changedAtUtc);
    }

    private void RecalculateTotals()
    {
        Subtotal = Money.Round(_orderItems.Sum(i => i.TotalPrice));
        TotalAmount = Money.Round(Subtotal - DiscountAmount + DeliveryCharge);
        TaxAmount = 0m;

        if (TotalAmount < 0)
        {
            throw new DomainException("Order total cannot be negative.");
        }
    }

    private void EnsureDiscountWithinSubtotal(decimal subtotal, decimal? discountAmount = null)
    {
        if ((discountAmount ?? DiscountAmount) > subtotal)
        {
            throw new DomainException("Discount cannot exceed the order subtotal.");
        }
    }

    private OrderItem GetItem(Guid orderItemId) =>
        _orderItems.SingleOrDefault(i => i.Id == orderItemId)
        ?? throw new DomainException("Order item was not found in this order.");

    private void EnsureDraft()
    {
        if (OrderStatus != OrderStatus.Draft)
        {
            throw new DomainException($"Order can only be modified while in Draft status (current status: {OrderStatus}).");
        }
    }

    [MemberNotNull(nameof(CustomerFirstName), nameof(CustomerLastName), nameof(CustomerEmail), nameof(CustomerPhoneNumber))]
    private void SetCustomerContact(string firstName, string lastName, string email, string phoneNumber)
    {
        CustomerFirstName = Guard.Required(firstName, "Customer first name");
        CustomerLastName = Guard.Required(lastName, "Customer last name");
        CustomerEmail = Guard.Email(email, "Customer email");
        CustomerPhoneNumber = Guard.Required(phoneNumber, "Customer phone number");
    }
}
