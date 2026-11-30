namespace SweetCreamAndGrill.Application.Features.Menus;

public enum CatalogueKind { Menu, Category, Product, Variant, Image }
public enum ProductChange { Active, Available, Featured, Archive }
public interface ICatalogueService
{
    Task<MenuDto[]> Menus(Guid? id, CancellationToken ct);
    Task<Guid> Menu(Guid? id, MenuInput input, DateTimeOffset? revision, CancellationToken ct);
    Task<CategoryDto[]> Categories(Guid? menu, Guid? id, CancellationToken ct);
    Task<Guid> Category(Guid? id, CategoryInput input, DateTimeOffset? revision, CancellationToken ct);
    Task Status(CatalogueKind kind, Guid id, bool active, CancellationToken ct);
    Task<Page<AdminProduct>> Products(ProductFilter filter, Guid? id, CancellationToken ct);
    Task<Guid> Product(Guid? id, ProductInput input, string? version, CancellationToken ct);
    Task ProductFlag(Guid id, ProductChange change, bool value, CancellationToken ct);
    Task<VariantDto[]> Variants(Guid product, CancellationToken ct);
    Task<Guid> Variant(Guid product, Guid? id, VariantInput input, string? version, CancellationToken ct);
    Task VariantFlag(Guid product, Guid id, bool? available, CancellationToken ct);
    Task<ImageDto[]> Images(Guid product, CancellationToken ct);
    Task<Guid> Image(Guid product, Guid? id, ImageInput? input, CancellationToken ct);
    Task<AllergenDto[]> Allergens(bool activeOnly, CancellationToken ct);
    Task<Guid> Allergen(Guid? id, AllergenInput input, CancellationToken ct);
    Task<WarningDto[]> Warnings(Guid product, CancellationToken ct);
    Task Assign(Guid product, Assignment[] items, CancellationToken ct);
    Task Reorder(CatalogueKind kind, Guid? product, ReorderRequest request, CancellationToken ct);
}
public interface IPublicCatalogue
{
    Task<PublicMenu> Menu(Guid? id, CancellationToken ct, DateTimeOffset? requested = null, Domain.Enums.OrderType? method = null);
    Task<ProductDetails> Details(Guid id, CancellationToken ct, DateTimeOffset? requested = null, Domain.Enums.OrderType? method = null);
    Task<Page<Summary>> Search(string? term, Guid? category, int page, int size, CancellationToken ct, DateTimeOffset? requested = null, Domain.Enums.OrderType? method = null);
    Task<Summary[]> Featured(int? limit, CancellationToken ct);
}