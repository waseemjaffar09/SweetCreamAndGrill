namespace SweetCreamAndGrill.Infrastructure.Persistence;

/// <summary>SQL Server schema names grouping tables by business module.</summary>
internal static class Schemas
{
    public const string Restaurant = "restaurant";
    public const string Menu = "menu";
    public const string Customization = "customization";
    public const string Allergens = "allergens";
    public const string Customers = "customers";
    public const string Orders = "orders";
    public const string Delivery = "delivery";
    public const string Payments = "payments";
    public const string Promotions = "promotions";
}
