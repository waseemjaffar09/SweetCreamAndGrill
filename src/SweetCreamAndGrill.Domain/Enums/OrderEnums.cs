namespace SweetCreamAndGrill.Domain.Enums;

public enum OrderType
{
    Collection = 1,
    Delivery = 2
}

public enum OrderStatus
{
    Draft = 1,
    Pending = 2,
    Accepted = 3,
    Preparing = 4,
    ReadyForCollection = 5,
    OutForDelivery = 6,
    Completed = 7,
    Cancelled = 8,
    Rejected = 9,
    AwaitingPayment = 10
}
