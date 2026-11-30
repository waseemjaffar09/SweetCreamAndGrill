using SweetCreamAndGrill.Domain.Common;
using SweetCreamAndGrill.Domain.Enums;
using SweetCreamAndGrill.Domain.Exceptions;

namespace SweetCreamAndGrill.Domain.Entities.Cart;

public enum CartStatus { Active = 1, Expired = 2, Converted = 3, Merged = 4 }
public sealed record ModifierQuote(Guid GroupId, Guid OptionId, decimal Price);

public sealed class Cart : AuditableEntity
{
    private readonly List<CartItem> _items = [];
    private readonly List<CartCoupon> _coupons = [];
    private Cart() { }
    public Cart(Guid restaurant, Guid? customer, string? guestHash, string currency, DateTimeOffset now, TimeSpan lifetime) : base(now)
    {
        if ((customer == null) == (guestHash == null) || customer == Guid.Empty || guestHash is { Length: not 64 }) throw new DomainException("Exactly one valid cart owner is required.");
        RestaurantId = Guard.NotEmpty(restaurant,"Restaurant"); CustomerId = customer; GuestTokenHash = guestHash;
        CurrencyCode = Guard.CurrencyCode(currency); Status = CartStatus.Active; ExpiresAtUtc = now + lifetime;
    }
    public Guid RestaurantId { get; private set; }
    public Guid? CustomerId { get; private set; }
    public string? GuestTokenHash { get; private set; }
    public string CurrencyCode { get; private set; } = null!;
    public OrderType? OrderType { get; private set; }
    public DateTimeOffset? RequestedFulfillmentAtUtc { get; private set; }
    public string? DeliveryPostcode { get; private set; }
    public string? AcceptedDeliveryTerms { get; private set; }
    public CartStatus Status { get; private set; }
    public bool PaymentLocked { get; private set; }
    public void LockPayment(DateTimeOffset now) { Edit(now); PaymentLocked=true; }
    public void ResolvePayment(bool captured,DateTimeOffset now)
    {
        if (!PaymentLocked || Status != CartStatus.Active) throw new DomainException("Cart has no active payment session.");
        PaymentLocked=false;
        if (captured) { Status=CartStatus.Converted; GuestTokenHash=null; }
        MarkUpdated(now);
    }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public Guid? QuotedOfferId { get; private set; }
    public decimal QuotedDiscount { get; private set; }
    public byte[] Version { get; private set; } = [];
    public IReadOnlyCollection<CartItem> Items => _items.AsReadOnly();
    public IReadOnlyCollection<CartCoupon> Coupons => _coupons.AsReadOnly();
    private void Edit(DateTimeOffset now)
    {
        if (PaymentLocked || Status != CartStatus.Active || now >= ExpiresAtUtc) throw new DomainException("Cart is not editable.");
        MarkUpdated(now);
    }
    public void RefreshExpiration(DateTimeOffset now, TimeSpan lifetime) { Edit(now); ExpiresAtUtc = now + lifetime; }
    public void MarkExpired(DateTimeOffset now) { if (Status == CartStatus.Active && now >= ExpiresAtUtc) { Status = CartStatus.Expired; MarkUpdated(now); } }
    public void MarkMerged(DateTimeOffset now) { Edit(now); Status = CartStatus.Merged; GuestTokenHash = null; }
    public void MarkConverted(DateTimeOffset now) { Edit(now); Status = CartStatus.Converted; GuestTokenHash = null; }
    public void SetFulfillment(OrderType type, DateTimeOffset? time, DateTimeOffset now,string? postcode = null)
    {
        var normalized = type == Enums.OrderType.Delivery ? ValueObjects.UkPostcode.Parse(postcode)?.Full ?? throw new DomainException("Enter a valid delivery postcode.") : null;
        Edit(now); OrderType = Guard.DefinedEnum(type,"Order type"); RequestedFulfillmentAtUtc = time?.ToUniversalTime();
        if (DeliveryPostcode != normalized || normalized == null) AcceptedDeliveryTerms = null;
        DeliveryPostcode = normalized;
    }
    public void AcceptDeliveryTerms(string signature,DateTimeOffset now) { Edit(now); AcceptedDeliveryTerms = signature; }
    public CartItem Item(Guid id) => _items.SingleOrDefault(i => i.Id == id) ?? throw new DomainException("Item is not in this cart.");
    public void RemoveItem(Guid id,DateTimeOffset now) { Edit(now); _items.Remove(Item(id)); }
    public void Clear(DateTimeOffset now) { Edit(now); _items.Clear(); _coupons.Clear(); }
    public void SetCoupon(Guid? id,DateTimeOffset now) { Edit(now); if (_coupons.SingleOrDefault()?.CouponId == id) return; _coupons.Clear(); if (id.HasValue) _coupons.Add(new CartCoupon(Id,id.Value,now)); }
    public void Put(Guid? replace,Guid product,Guid? variant,int quantity,string? instructions,decimal unit, IEnumerable<ModifierQuote> modifiers,DateTimeOffset now)
    {
        Edit(now); var picks = modifiers.OrderBy(m => m.GroupId).ThenBy(m => m.OptionId).ToArray();
        var old = replace.HasValue ? Item(replace.Value) : null;
        bool Same(CartItem i) => i.ProductId == product && i.ProductVariantId == variant && i.SpecialInstructions == instructions && i.Modifiers.OrderBy(m => m.ModifierGroupId).ThenBy(m => m.ModifierOptionId).Select(m => (m.ModifierGroupId,m.ModifierOptionId)).SequenceEqual(picks.Select(m => (m.GroupId,m.OptionId)));
        if (quantity <= 0) throw new DomainException("Quantity must be positive.");
        if (old != null && Same(old)) { old.ChangeQuantity(quantity,now); return; }
        var match = _items.FirstOrDefault(Same);
        if (old != null) _items.Remove(old);
        if (match != null) match.ChangeQuantity(checked(match.Quantity + quantity),now);
        else _items.Add(new CartItem(Id,product,variant,quantity,instructions,unit,picks,now));
    }
    public void AcceptItem(Guid id,decimal unit,ModifierQuote[] picks,DateTimeOffset now) { Edit(now); Item(id).Quote(unit,picks); }
    public void AcceptDiscount(Guid? offer,decimal discount,DateTimeOffset now) { Edit(now); QuotedOfferId = offer; QuotedDiscount = Guard.NotNegativeAmount(discount,"Discount"); }
}
public sealed class CartItem : AuditableEntity
{
    private readonly List<CartItemModifier> _modifiers = [];
    private CartItem() { }
    internal CartItem(Guid cart,Guid product,Guid? variant,int quantity,string? instructions,decimal unit,ModifierQuote[] picks,DateTimeOffset now) : base(now)
    {
        CartId = cart; ProductId = Guard.NotEmpty(product,"Product"); ProductVariantId = variant; ChangeQuantity(quantity,now); SpecialInstructions = instructions;
        if (picks.Select(p => p.OptionId).Distinct().Count() != picks.Length) throw new DomainException("Duplicate modifier selection.");
        _modifiers.AddRange(picks.Select(p => new CartItemModifier(Id,p))); Quote(unit,picks);
    }
    public Guid CartId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid? ProductVariantId { get; private set; }
    public int Quantity { get; private set; }
    public string? SpecialInstructions { get; private set; }
    public decimal LastQuotedUnitPrice { get; private set; }
    public decimal LastQuotedModifierTotal { get; private set; }
    public IReadOnlyCollection<CartItemModifier> Modifiers => _modifiers.AsReadOnly();
    internal void ChangeQuantity(int quantity,DateTimeOffset now) { if (quantity <= 0) throw new DomainException("Quantity must be positive."); Quantity = quantity; MarkUpdated(now); }
    internal void Quote(decimal unit,ModifierQuote[] picks)
    {
        LastQuotedUnitPrice = Guard.NotNegativeAmount(unit,"Unit price"); LastQuotedModifierTotal = Guard.NotNegativeAmount(picks.Sum(p => p.Price),"Modifiers");
        foreach (var m in _modifiers) m.Quote(picks.Single(p => p.OptionId == m.ModifierOptionId).Price);
    }
}
public sealed class CartItemModifier : BaseEntity
{
    private CartItemModifier() { }
    internal CartItemModifier(Guid item,ModifierQuote pick) { CartItemId = item; ModifierGroupId = Guard.NotEmpty(pick.GroupId,"Group"); ModifierOptionId = Guard.NotEmpty(pick.OptionId,"Option"); Quote(pick.Price); }
    public Guid CartItemId { get; private set; }
    public Guid ModifierGroupId { get; private set; }
    public Guid ModifierOptionId { get; private set; }
    public decimal LastQuotedAdditionalPrice { get; private set; }
    internal void Quote(decimal price) => LastQuotedAdditionalPrice = Guard.NotNegativeAmount(price,"Modifier price");
}
public sealed class CartCoupon : BaseEntity
{
    private CartCoupon() { }
    internal CartCoupon(Guid cart,Guid coupon,DateTimeOffset now) { CartId = cart; CouponId = Guard.NotEmpty(coupon,"Coupon"); AppliedAtUtc = now; }
    public Guid CartId { get; private set; }
    public Guid CouponId { get; private set; }
    public DateTimeOffset AppliedAtUtc { get; private set; }
}