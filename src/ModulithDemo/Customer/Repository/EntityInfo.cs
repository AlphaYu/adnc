namespace Adnc.Modulith.Customer.Repository;

public class EntityInfo : AbstractEntityInfo
{
    protected override Assembly GetEntityAssembly() => typeof(EntityInfo).Assembly;

    protected override void SetTableName(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Repository.Entities.Customer>().ToTable("mod_customer_customer");
        modelBuilder.Entity<TransactionLog>().ToTable("mod_customer_transaction_log");
        modelBuilder.Entity<EventTracker>().ToTable("mod_customer_eventtracker");
    }
}
