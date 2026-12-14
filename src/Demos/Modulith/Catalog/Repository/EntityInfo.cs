namespace Adnc.Modulith.Catalog.Repository;

internal class EntityInfo : AbstractEntityInfo
{
    protected override Assembly GetEntityAssembly() => typeof(EntityInfo).Assembly;

    protected override void SetTableName(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>().ToTable("mod_catalog_product");
        modelBuilder.Entity<StockRestoreOperation>().ToTable("mod_catalog_stock_restore_operation");
        modelBuilder.Entity<EventTracker>().ToTable("mod_catalog_eventtracker");
    }
}
