namespace Adnc.Demo.Cust.Api.Repository;

public class ModelConfigurationContributor : AbstractModelConfigurationContributor
{
    protected override Assembly GetEntityAssembly() => typeof(ModelConfigurationContributor).Assembly;

    protected override void SetTableName(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<EventTracker>().ToTable("cust_eventtracker");
        modelBuilder.Entity<Customer>().ToTable("cust_customer");
        modelBuilder.Entity<Finance>().ToTable("cust_finance");
        modelBuilder.Entity<TransactionLog>().ToTable("cust_transactionlog");
    }
}
