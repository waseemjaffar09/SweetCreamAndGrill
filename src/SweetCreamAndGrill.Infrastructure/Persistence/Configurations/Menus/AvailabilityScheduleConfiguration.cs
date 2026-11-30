using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SweetCreamAndGrill.Domain.Entities.Menus;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Configurations.Menus;

internal sealed class AvailabilityScheduleConfiguration : IEntityTypeConfiguration<MenuAvailabilitySchedule>, IEntityTypeConfiguration<ProductAvailabilitySchedule>
{
    private static void Configure<T>(EntityTypeBuilder<T> b,string table) where T : CatalogueInterval
    {
        b.ToTable(table,"menu",t => t.HasCheckConstraint("CK_" + table + "_Interval","[DayOfWeek] BETWEEN 0 AND 6 AND [StartTime] <> [EndTime]"));
        b.ConfigureId(); b.ConfigureAuditing();
        b.Property(x => x.StartTime).HasColumnType("time(0)"); b.Property(x => x.EndTime).HasColumnType("time(0)");
    }
    public void Configure(EntityTypeBuilder<MenuAvailabilitySchedule> b)
    {
        Configure(b,"MenuAvailabilitySchedules"); b.HasOne<Menu>().WithMany().HasForeignKey(x => x.MenuId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => new { x.MenuId,x.DayOfWeek,x.IsActive });
    }
    public void Configure(EntityTypeBuilder<ProductAvailabilitySchedule> b)
    {
        Configure(b,"ProductAvailabilitySchedules"); b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => new { x.ProductId,x.DayOfWeek,x.IsActive });
    }
}