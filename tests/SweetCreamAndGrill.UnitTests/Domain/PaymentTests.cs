using SweetCreamAndGrill.Domain.Entities.Payments;
using SweetCreamAndGrill.Domain.Enums;
using SweetCreamAndGrill.Domain.Exceptions;
using SweetCreamAndGrill.Domain.ValueObjects;

namespace SweetCreamAndGrill.UnitTests.Domain;

public class PaymentTests
{
    private static Payment CreatePaidPayment(decimal amount = 20.00m)
    {
        var payment = new Payment(Guid.NewGuid(), PaymentMethod.Card, new Money(amount, "GBP"), TestData.Now, "Stripe");
        payment.MarkPaid(TestData.Later(1), "pi_123");
        return payment;
    }

    [Fact]
    public void Constructor_WithNegativeAmount_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new Payment(Guid.NewGuid(), PaymentMethod.Card, new Money(-1m, "GBP"), TestData.Now));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void RequestRefund_WithZeroOrNegativeAmount_ThrowsDomainException(decimal amount)
    {
        var payment = CreatePaidPayment();

        Assert.Throws<DomainException>(() => payment.RequestRefund(amount, null, TestData.Later(2)));
    }

    [Fact]
    public void RequestRefund_ExceedingCapturedAmount_ThrowsDomainException()
    {
        var payment = CreatePaidPayment(20.00m);

        Assert.Throws<DomainException>(() => payment.RequestRefund(20.01m, null, TestData.Later(2)));
    }

    [Fact]
    public void RequestRefund_TotalOfRefundsExceedingCapturedAmount_ThrowsDomainException()
    {
        var payment = CreatePaidPayment(20.00m);
        var first = payment.RequestRefund(15.00m, "Missing item", TestData.Later(2));
        payment.CompleteRefund(first.Id, "re_1", TestData.Later(3));

        Assert.Throws<DomainException>(() => payment.RequestRefund(5.01m, null, TestData.Later(4)));
        Assert.Equal(PaymentStatus.PartiallyRefunded, payment.PaymentStatus);
        Assert.Equal(5.00m, payment.RefundableAmount);
    }

    [Fact]
    public void CompleteRefund_FullAmount_MarksPaymentRefunded()
    {
        var payment = CreatePaidPayment(20.00m);
        var refund = payment.RequestRefund(20.00m, "Order cancelled", TestData.Later(2));

        payment.CompleteRefund(refund.Id, "re_1", TestData.Later(3));

        Assert.Equal(PaymentStatus.Refunded, payment.PaymentStatus);
        Assert.Equal(RefundStatus.Succeeded, refund.RefundStatus);
        Assert.Equal(20.00m, payment.RefundedAmount);
    }

    [Fact]
    public void RequestRefund_OnUncapturedPayment_ThrowsDomainException()
    {
        var payment = new Payment(Guid.NewGuid(), PaymentMethod.Card, new Money(10m, "GBP"), TestData.Now);

        Assert.Throws<DomainException>(() => payment.RequestRefund(5m, null, TestData.Later(1)));
    }

    [Fact]
    public void FailedRefund_ReleasesRefundableAmount()
    {
        var payment = CreatePaidPayment(20.00m);
        var refund = payment.RequestRefund(20.00m, null, TestData.Later(2));

        payment.FailRefund(refund.Id, TestData.Later(3));

        Assert.Equal(20.00m, payment.RefundableAmount);
        Assert.Equal(PaymentStatus.Paid, payment.PaymentStatus);
    }
}
