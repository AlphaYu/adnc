namespace Adnc.Modulith.Ordering.Repository.Entities.Config;

internal class OrderConfig : AbstractEntityTypeConfiguration<Order>
{
    public override void Configure(EntityTypeBuilder<Order> builder)
    {
        base.Configure(builder);

        builder.Property(x => x.Status).HasMaxLength(Order.Status_MaxLength);
        builder.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.OrderId);
    }
}

internal class OrderItemConfig : AbstractEntityTypeConfiguration<OrderItem>
{
    public override void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        base.Configure(builder);
    }
}
