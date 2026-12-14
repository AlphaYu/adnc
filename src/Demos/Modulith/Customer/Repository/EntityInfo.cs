namespace Adnc.Modulith.Customer.Repository;

internal class EntityInfo : AbstractEntityInfo
{
    protected override Assembly GetEntityAssembly() => typeof(EntityInfo).Assembly;

    protected override void SetTableName(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Repository.Entities.Customer>().ToTable("mod_customer_customer");
        modelBuilder.Entity<RefundOperation>().ToTable("mod_customer_refund_operation");
        modelBuilder.Entity<TransactionLog>().ToTable("mod_customer_transaction_log");
        modelBuilder.Entity<EventTracker>().ToTable("mod_customer_eventtracker");
    }
}
