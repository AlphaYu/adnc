using Adnc.Demo.Whse.Domain.Aggregates.WarehouseAggregate;
using Adnc.Infra.Repository.EfCore;

namespace Adnc.Demo.Whse.Domain.EntityConfig;

public class WarehouseConfig : AbstractEntityTypeConfiguration<Warehouse>
{
    public override void Configure(EntityTypeBuilder<Warehouse> builder)
    {
        base.Configure(builder);

        builder.Property(x => x.BlockedQty).IsRequired();
        builder.Property(x => x.Qty).IsRequired();

        builder.OwnsOne(x => x.Position, y =>
        {
            y.Property(x => x.Code).IsRequired().HasColumnName("positioncode").HasMaxLength(Warehouse.Code_MaxLength);
            y.Property(x => x.Description).HasColumnName("positiondescription").HasMaxLength(Warehouse.Description_MaxLength);
        });
    }
}
