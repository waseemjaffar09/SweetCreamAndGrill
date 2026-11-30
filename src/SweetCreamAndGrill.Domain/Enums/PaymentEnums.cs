namespace SweetCreamAndGrill.Domain.Enums;

public enum PaymentMethod
{
    Cash = 1,
    Card = 2
}

public enum PaymentStatus
{
    Pending = 1,
    Processing = 2,
    Paid = 3,
    Failed = 4,
    Cancelled = 5,
    PartiallyRefunded = 6,
    Refunded = 7
}

public enum RefundStatus
{
    Pending = 1,
    Processing = 2,
    Succeeded = 3,
    Failed = 4,
    Cancelled = 5
}
