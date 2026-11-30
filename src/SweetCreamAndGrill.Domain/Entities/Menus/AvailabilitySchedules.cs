using SweetCreamAndGrill.Domain.Common;
using SweetCreamAndGrill.Domain.Exceptions;

namespace SweetCreamAndGrill.Domain.Entities.Menus;

public abstract class CatalogueInterval : AuditableEntity
{
    protected CatalogueInterval() { }
    protected CatalogueInterval(DayOfWeek day,TimeOnly start,TimeOnly end,bool active,DateTimeOffset now) : base(now)
    {
        DayOfWeek = Guard.DefinedEnum(day,"Day of week");
        if (start == end) throw new DomainException("Schedule boundaries must differ.");
        StartTime = start; EndTime = end; IsActive = active;
    }
    public DayOfWeek DayOfWeek { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public bool IsActive { get; private set; }
}
public sealed class MenuAvailabilitySchedule : CatalogueInterval
{
    private MenuAvailabilitySchedule() { }
    public MenuAvailabilitySchedule(Guid id,DayOfWeek day,TimeOnly start,TimeOnly end,bool active,DateTimeOffset now) : base(day,start,end,active,now) => MenuId = Guard.NotEmpty(id,"Menu");
    public Guid MenuId { get; private set; }
}
public sealed class ProductAvailabilitySchedule : CatalogueInterval
{
    private ProductAvailabilitySchedule() { }
    public ProductAvailabilitySchedule(Guid id,DayOfWeek day,TimeOnly start,TimeOnly end,bool active,DateTimeOffset now) : base(day,start,end,active,now) => ProductId = Guard.NotEmpty(id,"Product");
    public Guid ProductId { get; private set; }
}