using Adnc.Demo.Maint.Repository.Entities;

namespace Adnc.Demo.Maint.Repository;

public class EntityInfo : AbstractEntityInfo
{
    protected override Assembly GetEntityAssembly() => typeof(EntityInfo).Assembly;

    protected override void SetTableName(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<EventTracker>().ToTable("maint_eventtracker");
    }
}
