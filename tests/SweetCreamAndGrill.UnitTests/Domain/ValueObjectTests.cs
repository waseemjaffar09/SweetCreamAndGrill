using SweetCreamAndGrill.Domain.Entities.Restaurants;
using SweetCreamAndGrill.Domain.Exceptions;
using SweetCreamAndGrill.Domain.ValueObjects;

namespace SweetCreamAndGrill.UnitTests.Domain;

public class ValueObjectTests
{
    [Fact]
    public void Money_WithSameAmountAndCurrency_AreEqual()
    {
        var first = new Money(10.5m, "gbp");
        var second = new Money(10.50m, "GBP");

        Assert.Equal(first, second);
        Assert.True(first == second);
    }

    [Fact]
    public void Money_WithDifferentCurrency_AreNotEqual()
    {
        Assert.NotEqual(new Money(10m, "GBP"), new Money(10m, "EUR"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("GB")]
    [InlineData("GBPX")]
    [InlineData("12A")]
    public void Money_WithInvalidCurrencyCode_ThrowsDomainException(string currencyCode)
    {
        Assert.Throws<DomainException>(() => new Money(1m, currencyCode));
    }

    [Fact]
    public void Money_AddingDifferentCurrencies_ThrowsDomainException()
    {
        var pounds = new Money(10m, "GBP");
        var euros = new Money(10m, "EUR");

        Assert.Throws<DomainException>(() => pounds + euros);
        Assert.Throws<DomainException>(() => pounds - euros);
    }

    [Fact]
    public void Money_Arithmetic_AppliesConsistentRounding()
    {
        var price = new Money(2.675m, "GBP");

        Assert.Equal(2.68m, price.Amount);
        Assert.Equal(new Money(5.36m, "GBP"), price * 2);
        Assert.Equal(new Money(3.68m, "GBP"), price + new Money(1m, "GBP"));
        Assert.Equal(new Money(1.68m, "GBP"), price - new Money(1m, "GBP"));
        Assert.Equal(0.33m, new Money(1m, "GBP").Multiply(1m / 3m).Amount);
    }

    [Fact]
    public void Address_WithSameValues_AreEqualAndNormalised()
    {
        var first = new Address(" 1 High Road ", null, "London", null, "n1   1aa", "gb");
        var second = new Address("1 High Road", "  ", "London", "", "N1 1AA", "GB");

        Assert.Equal(first, second);
        Assert.Equal("N1 1AA", first.Postcode);
        Assert.Equal("GB", first.CountryCode);
    }

    [Theory]
    [InlineData("", "London", "N1 1AA", "GB")]
    [InlineData("1 High Road", " ", "N1 1AA", "GB")]
    [InlineData("1 High Road", "London", "", "GB")]
    [InlineData("1 High Road", "London", "N1 1AA", "GBR")]
    public void Address_WithMissingOrInvalidRequiredFields_ThrowsDomainException(
        string line1, string city, string postcode, string countryCode)
    {
        Assert.Throws<DomainException>(() => new Address(line1, null, city, null, postcode, countryCode));
    }

    [Fact]
    public void OpeningHour_PastMidnight_CoversLateNightOnFollowingDay()
    {
        var hours = OpeningHour.Open(Guid.NewGuid(), DayOfWeek.Friday, new TimeOnly(17, 0), new TimeOnly(2, 0));

        Assert.True(hours.EndsNextDay);
        Assert.True(hours.Covers(DayOfWeek.Friday, new TimeOnly(23, 30)));
        Assert.True(hours.Covers(DayOfWeek.Saturday, new TimeOnly(1, 30)));
        Assert.False(hours.Covers(DayOfWeek.Saturday, new TimeOnly(2, 0)));
        Assert.False(hours.Covers(DayOfWeek.Friday, new TimeOnly(16, 59)));
    }
}
