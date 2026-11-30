using System.ComponentModel.DataAnnotations;

namespace SweetCreamAndGrill.Application.Features.Menus;

public sealed record MenuInput([Required, MaxLength(200)] string Name, [Required, MaxLength(200)] string Slug, [MaxLength(4000)] string? Description, [Range(0,int.MaxValue)] int DisplayOrder);
public sealed record MenuDto(Guid Id, Guid RestaurantId, string Name, string Slug, string? Description, int DisplayOrder, bool IsActive, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);
public sealed record CategoryInput(Guid MenuId, Guid? ParentCategoryId, [Required, MaxLength(200)] string Name, [Required, MaxLength(200)] string Slug, [MaxLength(4000)] string? Description, [MaxLength(2048)] string? ImageUrl, [Range(0,int.MaxValue)] int DisplayOrder);
public sealed record CategoryDto(Guid Id, Guid MenuId, Guid? ParentCategoryId, string Name, string Slug, string? Description, string? ImageUrl, int DisplayOrder, bool IsActive, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);
public sealed record ProductInput(Guid CategoryId, [Required, MaxLength(200)] string Name, [Required, MaxLength(200)] string Slug, [MaxLength(4000)] string? Description, decimal BasePrice, [Range(0,int.MaxValue)] int DisplayOrder);
public sealed record AdminProduct(Guid Id, Guid CategoryId, string Name, string Slug, string? Description, decimal BasePrice, int DisplayOrder, bool IsActive, bool IsAvailable, bool IsFeatured, bool IsArchived, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc, byte[] Version);
public sealed record VariantInput([Required, MaxLength(200)] string Name, [MaxLength(4000)] string? Description, decimal Price, [MaxLength(100)] string? Sku, [Range(0,int.MaxValue)] int DisplayOrder, bool IsDefault, bool IsActive, bool IsAvailable);
public sealed record VariantDto(Guid Id, string Name, string? Description, decimal Price, string? Sku, int DisplayOrder, bool IsDefault, bool IsActive, bool IsAvailable, byte[] Version);
public sealed record ImageInput([Required, MaxLength(2048)] string ImageUrl, [MaxLength(500)] string? AltText, [Range(0,int.MaxValue)] int DisplayOrder, bool IsPrimary, bool IsActive);
public sealed record ImageDto(Guid Id, string ImageUrl, string? AltText, int DisplayOrder, bool IsPrimary, bool IsActive);
public sealed record AllergenInput([Required, MaxLength(200)] string Name, [Required, MaxLength(50)] string Code, [MaxLength(4000)] string? Description, bool IsActive);
public sealed record AllergenDto(Guid Id, string Name, string Code, string? Description, bool IsActive);
public sealed record Assignment(Guid AllergenId, bool MayContain);
public sealed record WarningDto(Guid AllergenId, string Name, string Code, bool MayContain);
public sealed record Position(Guid Id, [Range(0,int.MaxValue)] int DisplayOrder);
public sealed record ReorderRequest(Guid? ParentId, [Required, MinLength(1), MaxLength(500)] Position[] Items);
public sealed record StatusRequest(bool IsActive);
public sealed record AvailabilityRequest(bool IsAvailable);
public sealed record FeaturedRequest(bool IsFeatured);
public sealed record ProductFilter(Guid? MenuId = null, Guid? CategoryId = null, [MaxLength(120)] string? Search = null, bool? IsActive = null, bool? IsAvailable = null, bool? IsFeatured = null, bool IsArchived = false, string Sort = "displayOrder", bool Descending = false, [Range(1,1000000)] int Page = 1, [Range(1,100)] int PageSize = 25);
public sealed record Page<T>(T[] Items, int PageNumber, int PageSize, int TotalCount) { public int TotalPages => (int)Math.Ceiling((decimal)TotalCount / PageSize); }
public sealed record Summary(Guid ProductId, Guid CategoryId, string Name, string Slug, string? Description, string? PrimaryImageUrl, string? PrimaryImageAltText, decimal BasePrice, decimal? MinimumPrice, decimal? MaximumPrice, bool HasVariants, bool IsAvailable, bool IsOrderable, bool IsFeatured, int DisplayOrder, string CurrencyCode)
{
    public bool IsCurrentlyAvailable { get; init; }
    public string AvailabilityReason { get; init; } = "Available";
    public string AvailabilityMessage { get; init; } = "Available for ordering.";
    public string? ThumbnailUrl { get; init; }
}
public sealed record CategoryNode(Guid Id, string Name, string Slug, string? Description, string? ImageUrl, int DisplayOrder, CategoryNode[] Subcategories, Summary[] Products);
public sealed record MenuNode(Guid Id, string Name, string Slug, string? Description, int DisplayOrder, CategoryNode[] Categories);
public sealed record PublicMenu(Guid RestaurantId, string CurrencyCode, MenuNode[] Menus);
public sealed record PublicVariant(Guid Id, string Name, string? Description, decimal Price, int DisplayOrder, bool IsDefault, bool IsAvailable);
public sealed record PublicImage(Guid Id, string ImageUrl, string? AltText, int DisplayOrder, bool IsPrimary);
public sealed record ProductDetails(Summary Product, string CategoryName, Guid MenuId, PublicVariant[] Variants, PublicImage[] Images, string AllergenInformation, WarningDto[] Allergens, Modifiers.PublicGroup[] ModifierGroups)
{
    public string AvailabilityReason => Product.AvailabilityReason;
}

public static class CatalogueRules
{
    public static global::SweetCreamAndGrill.Application.Common.Exceptions.ValidationException Invalid(string field, string message) => new(new Dictionary<string,string[]> { [field] = [message] });
    public static void Price(decimal value)
    {
        if (value < 0 || value >= 10000000000000000m || value != decimal.Round(value,2)) throw Invalid("price", "Supply a non-negative GBP price with at most two decimal places.");
    }
    public static void Parent(Guid? id, Guid? parent, IReadOnlyDictionary<Guid,Guid?> sameMenu)
    {
        var seen = new HashSet<Guid>();
        while (parent is Guid p)
        {
            if (p == id || !seen.Add(p) || !sameMenu.TryGetValue(p, out parent)) throw Invalid("parentCategoryId", "Parent must be in the same menu and must not create a cycle.");
            if (seen.Count >= 12) throw Invalid("parentCategoryId", "Category hierarchy is too deep.");
        }
    }
    public static void Image(string? url, string[] hosts)
    {
        if (url == null) return;
        if (!url.Any(c => char.IsControl(c) || char.IsWhiteSpace(c)) && url.IndexOfAny(['\\','%']) < 0 && !url.Split('/').Any(s => s is "." or ".."))
        {
            if (url.StartsWith('/') && !url.StartsWith("//")) return;
            if (Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme == "https" && u.UserInfo.Length == 0 && u.IsDefaultPort && hosts.Contains(u.IdnHost,StringComparer.OrdinalIgnoreCase)) return;
        }
        throw Invalid("imageUrl", "Use an application-relative path or an approved HTTPS image host.");
    }
}