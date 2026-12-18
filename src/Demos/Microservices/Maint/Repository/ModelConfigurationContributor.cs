using Adnc.Demo.Maint.Repository.Entities;

namespace Adnc.Demo.Maint.Repository;

public class ModelConfigurationContributor : AbstractModelConfigurationContributor
{
    protected override Assembly GetEntityAssembly() => typeof(ModelConfigurationContributor).Assembly;

    protected override void SetTableName(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<EventTracker>().ToTable("maint_eventtracker");
    }
}
