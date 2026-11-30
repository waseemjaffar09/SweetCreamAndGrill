using SweetCreamAndGrill.Domain.Entities.Promotions;
using SweetCreamAndGrill.Domain.Enums;
using SweetCreamAndGrill.Domain.Exceptions;

namespace SweetCreamAndGrill.UnitTests.Domain;

public class PromotionTests
{
    private static Offer CreateOffer(
        DiscountType discountType = DiscountType.Percentage,
        decimal discountValue = 10m,
        decimal minimumOrderAmount = 0m,
        DateTimeOffset? endsAtUtc = null) =>
        new(Guid.NewGuid(), "Weekday deal", OfferType.OrderDiscount, discountType, discountValue,
            minimumOrderAmount, TestData.Now, endsAtUtc, TestData.Now);

    [Theory]
    [InlineData(-1)]
    [InlineData(100.01)]
    public void Constructor_WithInvalidPercentage_ThrowsDomainException(decimal percentage)
    {
        Assert.Throws<DomainException>(() => CreateOffer(DiscountType.Percentage, percentage));
    }

    [Fact]
    public void Constructor_WithNegativeFixedDiscount_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => CreateOffer(DiscountType.FixedAmount, -0.01m));
    }

    [Fact]
    public void Constructor_WithEndBeforeStart_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => CreateOffer(endsAtUtc: TestData.Now.AddDays(-1)));
    }

    [Fact]
    public void Constructor_WithNegativeMinimumOrderAmount_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => CreateOffer(minimumOrderAmount: -1m));
    }

    [Fact]
    public void CalculateDiscount_Percentage_RoundsToPence()
    {
        var offer = CreateOffer(DiscountType.Percentage, 15m);

        Assert.Equal(1.87m, offer.CalculateDiscount(12.45m));
    }

    [Fact]
    public void CalculateDiscount_FixedAmount_NeverExceedsEligibleAmountAndRespectsMinimum()
    {
        var offer = CreateOffer(DiscountType.FixedAmount, 5m, minimumOrderAmount: 3m);

        Assert.Equal(4m, offer.CalculateDiscount(4m));
        Assert.Equal(0m, offer.CalculateDiscount(2.99m));
    }

    [Fact]
    public void Coupon_WithEmptyCode_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new Coupon(Guid.NewGuid(), "  ", TestData.Now));
    }

    [Fact]
    public void Coupon_RecordUsage_StopsAtMaximumUsage()
    {
        var coupon = new Coupon(Guid.NewGuid(), " save10 ", TestData.Now, maximumUsageCount: 1);

        coupon.RecordUsage(TestData.Later(1));

        Assert.Equal("SAVE10", coupon.Code);
        Assert.Equal(1, coupon.UsageCount);
        Assert.False(coupon.CanBeUsed);
        Assert.Throws<DomainException>(() => coupon.RecordUsage(TestData.Later(2)));
    }
}
