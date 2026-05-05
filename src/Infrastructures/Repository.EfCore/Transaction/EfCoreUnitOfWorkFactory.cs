using Microsoft.Extensions.DependencyInjection;

namespace Adnc.Infra.Repository.EfCore.Transaction;

public sealed class EfCoreUnitOfWorkFactory(IServiceProvider sp) : IUnitOfWorkFactory
{
    public IUnitOfWork Create()
    {
        var moduleNames = EntityModuleMap.GetModules();
        return moduleNames.Count switch
        {
            0 => throw new InvalidOperationException("No EF Core module has been registered for IUnitOfWork resolution."),
            1 => Create(moduleNames[0]),
            _ => throw new InvalidOperationException("Multiple EF Core modules have been registered. Resolve IUnitOfWork with Create(string moduleName) or Create<TEntity>().")
        };
    }

    public IUnitOfWork Create(string moduleName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(moduleName, nameof(moduleName));
        return sp.GetRequiredKeyedService<IUnitOfWork>(moduleName);
    }

    public IUnitOfWork Create<TEntity>() where TEntity : Entity, IEfEntity<long>
        => Create(EntityModuleMap.Get(typeof(TEntity)));
}
