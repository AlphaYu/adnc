namespace Adnc.Infra.Repository;

public interface IUnitOfWorkFactory
{
    IUnitOfWork Create();

    IUnitOfWork Create(string moduleName);

    IUnitOfWork Create<TEntity>() where TEntity : Entity, IEfEntity<long>;
}
