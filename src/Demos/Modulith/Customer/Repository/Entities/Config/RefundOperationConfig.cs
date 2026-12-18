namespace Adnc.Modulith.Customer.Repository.Entities.Config;

internal class RefundOperationConfig : AbstractEntityTypeConfiguration<RefundOperation>
{
    public override void Configure(EntityTypeBuilder<RefundOperation> builder)
    {
        base.Configure(builder);

        builder.HasIndex(x => x.OrderId).IsUnique();
    }
}
