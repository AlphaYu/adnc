namespace Adnc.Modulith.Catalog.Repository;

internal class ModelConfigurationContributor : AbstractModelConfigurationContributor
{
    protected override Assembly GetEntityAssembly() => typeof(ModelConfigurationContributor).Assembly;

    protected override void SetTableName(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>().ToTable("mod_catalog_product");
        modelBuilder.Entity<StockRestoreOperation>().ToTable("mod_catalog_stock_restore_operation");
        modelBuilder.Entity<EventTracker>().ToTable("mod_catalog_eventtracker");
    }
}
