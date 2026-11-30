using System.ComponentModel.DataAnnotations;
using SweetCreamAndGrill.Application.Features.Menus;
using SweetCreamAndGrill.Domain.Enums;

namespace SweetCreamAndGrill.Application.Features.Modifiers;

public sealed record GroupInput([Required, MaxLength(200)] string Name, [MaxLength(4000)] string? Description, ModifierSelectionType SelectionType, int MinimumSelections, int MaximumSelections, int DisplayOrder);
public sealed record GroupDto(Guid Id, Guid RestaurantId, string Name, string? Description, ModifierSelectionType SelectionType, int MinimumSelections, int MaximumSelections, int DisplayOrder, bool IsActive, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc)
{
    public bool IsRequired => MinimumSelections > 0;
}
public sealed record OptionInput([Required, MaxLength(200)] string Name, [MaxLength(4000)] string? Description, decimal AdditionalPrice, int DisplayOrder, bool IsDefault);
public sealed record OptionDto(Guid Id, Guid ModifierGroupId, string Name, string? Description, decimal AdditionalPrice, int DisplayOrder, bool IsDefault, bool IsActive, bool IsAvailable, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);
public sealed record LinkInput(Guid ModifierGroupId, int DisplayOrder, int? MinimumSelectionsOverride, int? MaximumSelectionsOverride, bool IsActive = true);
public sealed record LinkDto(Guid Id, Guid ProductId, string ProductName, Guid ModifierGroupId, string GroupName, int DisplayOrder, int? MinimumSelectionsOverride, int? MaximumSelectionsOverride, bool IsActive);
public sealed record PublicOption(Guid ModifierOptionId, string Name, string? Description, decimal AdditionalPrice, bool IsDefault, bool IsAvailable, int DisplayOrder, WarningDto[] Allergens);
public sealed record PublicGroup(Guid AssignmentId, Guid ModifierGroupId, string Name, string? Description, ModifierSelectionType SelectionType, int MinimumSelections, int MaximumSelections, int DisplayOrder, PublicOption[] Options)
{
    public bool IsRequired => MinimumSelections > 0;
    public int AvailableOptionsCount => Options.Count(o => o.IsAvailable);
}
public sealed record Selection(Guid ModifierGroupId, [Required, MaxLength(500)] Guid[] SelectedModifierOptionIds);
public sealed record PreviewRequest(Guid? ProductId, Guid? ProductVariantId, int Quantity, [Required, MaxLength(500)] Selection[] SelectedModifierGroups, string? SpecialInstructions);
public sealed record SelectedOption(Guid ModifierGroupId, string ModifierGroupName, Guid ModifierOptionId, string ModifierOptionName, decimal AdditionalPrice);
public sealed record Preview(Guid ProductId, string ProductName, Guid? ProductVariantId, string? VariantName, string CurrencyCode, int Quantity, decimal BaseUnitPrice, decimal ModifierTotalPerUnit, decimal CustomizedUnitPrice, decimal LineTotal, SelectedOption[] SelectedModifiers, WarningDto[] KnownAllergens, bool HasIncompleteAllergenInformation);
public sealed record CustomizationLimits(int MaxQuantity, int MaxInstructionsLength);

public interface IModifierManagement
{
    Task<Page<GroupDto>> Groups(Guid? id, string? search, bool? active, ModifierSelectionType? type, int page, int size, CancellationToken ct);
    Task<Guid> SaveGroup(Guid? id, GroupInput input, DateTimeOffset? revision, CancellationToken ct);
    Task GroupStatus(Guid id, bool active, CancellationToken ct);
    Task<OptionDto[]> Options(Guid group, CancellationToken ct);
    Task<Guid> SaveOption(Guid group, Guid? id, OptionInput input, DateTimeOffset? revision, CancellationToken ct);
    Task OptionState(Guid group, Guid id, bool? active, bool? available, CancellationToken ct);
    Task<LinkDto[]> Links(Guid? product, Guid? group, CancellationToken ct);
    Task<Guid> SaveLink(Guid product, Guid? id, LinkInput? input, CancellationToken ct);
    Task Sort(Guid? group, Guid? product, ReorderRequest input, CancellationToken ct);
    Task<WarningDto[]> OptionWarnings(Guid id, CancellationToken ct);
    Task ReplaceWarnings(Guid id, Assignment[] items, CancellationToken ct);
}