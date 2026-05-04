using Microsoft.Extensions.DependencyInjection;

namespace Adnc.Infra.Repository.EfCore.Repositories;

public class EfRepositoryForwarder<TEntity> : EfRepository<TEntity> where TEntity : EfEntity, new()
{
    public EfRepositoryForwarder(IServiceProvider sp)
        : base(
            sp.GetRequiredKeyedService<AdncDbContext>(EntityModuleMap.Get(typeof(TEntity))),
            sp.GetRequiredService<Operater>(),
            sp.GetService<IAdoQuerierRepository>()
         )
    {
        EntityModuleMap.CurrentModule = EntityModuleMap.Get(typeof(TEntity));
    }
}
