using System.Reflection;
using Adnc.Demo.Ord.Domain.Aggregates.OrderAggregate;
using Adnc.Demo.Ord.Repository.Entities;
using Adnc.Infra.Repository.EfCore;
using Adnc.Shared.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Adnc.Demo.Ord.Repository;

public sealed class ModelConfigurationContributor : AbstractModelConfigurationContributor
{
    protected override Assembly GetEntityAssembly() => typeof(Order).Assembly;

    protected override Assembly GetConfigurationAssembly() => typeof(ModelConfigurationContributor).Assembly;

    protected override List<Type> GetEntityTypes(Assembly assembly)
    {
        var typeList = assembly.GetTypes().Where(type => !type.IsAbstract && typeof(DomainEntity).IsAssignableFrom(type)).ToList();
        typeList.Add(typeof(EventTracker));
        return typeList;
    }

    protected override void SetTableName(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<EventTracker>().ToTable("sys_eventtracker");
    }
}
