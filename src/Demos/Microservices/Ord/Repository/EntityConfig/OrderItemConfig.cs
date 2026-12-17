using Adnc.Demo.Ord.Domain.Aggregates.OrderAggregate;
using Adnc.Infra.Repository.EfCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Adnc.Demo.Ord.Repository.EntityConfig;

public class OrderItemConfig : AbstractEntityTypeConfiguration<OrderItem>
{
    public override void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        base.Configure(builder);

        builder.Property(x => x.OrderId).IsRequired();

        builder.OwnsOne(x => x.Product, y =>
         {
             y.Property(z => z.Id).IsRequired().HasColumnName("productid");
             y.Property(z => z.Name).IsRequired().HasMaxLength(OrderItem.Name_MaxLength).HasColumnName("productname");
             y.Property(z => z.Price).IsRequired().HasColumnName("productprice").HasColumnType("decimal(18,4)");
         });

        builder.Property(x => x.Count).IsRequired();
    }
}
