namespace Adnc.Demo.Whse.Domain.Entities;

public class EntityInfo : AbstractDomainEntityInfo
{
    protected override Assembly GetEntityAssembly() => typeof(EntityInfo).Assembly;

    protected override void SetTableName(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<EventTracker>().ToTable("whse_eventtracker");
    }
}
