namespace Adnc.Modulith.Catalog.Repository.Entities.Config;

internal class StockRestoreOperationConfig : AbstractEntityTypeConfiguration<StockRestoreOperation>
{
    public override void Configure(EntityTypeBuilder<StockRestoreOperation> builder)
    {
        base.Configure(builder);

        builder.HasIndex(x => x.OrderId).IsUnique();
    }
}
