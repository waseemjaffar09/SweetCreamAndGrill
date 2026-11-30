using SweetCreamAndGrill.Domain.Entities.Customization;
using SweetCreamAndGrill.Domain.Enums;
using SweetCreamAndGrill.Domain.Exceptions;

namespace SweetCreamAndGrill.UnitTests.Domain;

public class ModifierTests
{
    private static readonly Guid RestaurantId = Guid.NewGuid();

    private static ModifierGroup CreateGroup(ModifierSelectionType type, int min, int max) =>
        new(RestaurantId, "Choose your sauce", type, min, max, TestData.Now);

    [Fact]
    public void Constructor_SingleSelectionRequiredGroup_IsValid()
    {
        var group = CreateGroup(ModifierSelectionType.Single, 1, 1);

        Assert.Equal(ModifierSelectionType.Single, group.SelectionType);
        Assert.True(group.IsRequired);
        Assert.True(group.IsActive);
    }

    [Fact]
    public void Constructor_MultipleSelectionOptionalGroup_IsValidAndAllowsZeroSelections()
    {
        var group = CreateGroup(ModifierSelectionType.Multiple, 0, 5);

        Assert.Equal(0, group.MinimumSelections);
        Assert.Equal(5, group.MaximumSelections);
        Assert.False(group.IsRequired);
    }

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(0, 0)]
    [InlineData(3, 2)]
    public void Constructor_WithInvalidMinimumAndMaximum_ThrowsDomainException(int min, int max)
    {
        Assert.Throws<DomainException>(() => CreateGroup(ModifierSelectionType.Multiple, min, max));
    }

    [Fact]
    public void Constructor_SingleSelectionGroupAllowingMultipleSelections_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => CreateGroup(ModifierSelectionType.Single, 0, 2));
    }

    [Fact]
    public void ModifierOption_WithNegativePrice_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new ModifierOption(Guid.NewGuid(), "Extra cheese", -0.50m, TestData.Now));
    }

    [Fact]
    public void ProductModifierGroup_WithValidOverrides_UsesEffectiveRules()
    {
        var group = CreateGroup(ModifierSelectionType.Multiple, 0, 5);

        var assignment = new ProductModifierGroup(Guid.NewGuid(), group, 0, minimumSelectionsOverride: 1, maximumSelectionsOverride: 3);

        Assert.Equal(1, assignment.GetEffectiveMinimumSelections(group));
        Assert.Equal(3, assignment.GetEffectiveMaximumSelections(group));
        Assert.True(assignment.IsRequired(group));
    }

    [Fact]
    public void ProductModifierGroup_WithoutOverrides_UsesGroupRules()
    {
        var group = CreateGroup(ModifierSelectionType.Multiple, 0, 5);

        var assignment = new ProductModifierGroup(Guid.NewGuid(), group);

        Assert.Equal(0, assignment.GetEffectiveMinimumSelections(group));
        Assert.Equal(5, assignment.GetEffectiveMaximumSelections(group));
    }

    [Theory]
    [InlineData(4, 3)]
    [InlineData(-1, null)]
    [InlineData(null, 0)]
    public void ProductModifierGroup_WithContradictoryOverrides_ThrowsDomainException(int? min, int? max)
    {
        var group = CreateGroup(ModifierSelectionType.Multiple, 0, 5);

        Assert.Throws<DomainException>(() => new ProductModifierGroup(Guid.NewGuid(), group, 0, min, max));
    }

    [Fact]
    public void ProductModifierGroup_OverrideContradictingSingleSelection_ThrowsDomainException()
    {
        var group = CreateGroup(ModifierSelectionType.Single, 0, 1);

        Assert.Throws<DomainException>(() => new ProductModifierGroup(Guid.NewGuid(), group, 0, null, 2));
    }

    [Fact]
    public void ValidateSelectionCount_OutsideEffectiveRange_ThrowsDomainException()
    {
        var group = CreateGroup(ModifierSelectionType.Multiple, 0, 5);
        var assignment = new ProductModifierGroup(Guid.NewGuid(), group, 0, 1, 2);

        assignment.ValidateSelectionCount(group, 2);
        Assert.Throws<DomainException>(() => assignment.ValidateSelectionCount(group, 0));
        Assert.Throws<DomainException>(() => assignment.ValidateSelectionCount(group, 3));
    }

    [Fact]
    public void ProductModifierGroup_WithDifferentGroup_ThrowsDomainException()
    {
        var group = CreateGroup(ModifierSelectionType.Multiple, 0, 5);
        var otherGroup = CreateGroup(ModifierSelectionType.Multiple, 0, 5);
        var assignment = new ProductModifierGroup(Guid.NewGuid(), group);

        Assert.Throws<DomainException>(() => assignment.GetEffectiveMinimumSelections(otherGroup));
    }
}
