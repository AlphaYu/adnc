using Microsoft.Extensions.DependencyInjection;

namespace Adnc.Infra.Repository.EfCore.Repositories;

public class EfBasicRepositoryForwarder<TEntity> : EfBasicRepository<TEntity> where TEntity : Entity, IEfEntity<long>
{
    public EfBasicRepositoryForwarder(IServiceProvider sp)
        : base(
            sp.GetRequiredKeyedService<AdncDbContext>(EntityModuleMap.Get(typeof(TEntity)))
         )
    {
        EntityModuleMap.CurrentModule = EntityModuleMap.Get(typeof(TEntity));
    }
}
