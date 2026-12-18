namespace Adnc.Modulith.Ordering.Repository;

internal class ModelConfigurationContributor : AbstractModelConfigurationContributor
{
    protected override Assembly GetEntityAssembly() => typeof(ModelConfigurationContributor).Assembly;

    protected override void SetTableName(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>().ToTable("mod_ordering_order");
        modelBuilder.Entity<OrderItem>().ToTable("mod_ordering_order_item");
        modelBuilder.Entity<EventTracker>().ToTable("mod_ordering_eventtracker");
    }
}
