using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Adnc.Infra.Repository.EfCore.MySql.Transaction;

public class MySqlUnitOfWorkForwarder<TDbContext>(IServiceProvider sp) : MySqlUnitOfWork<TDbContext>(
            sp.GetRequiredKeyedService<TDbContext>(EntityModuleMap.CurrentModule)
            , sp.GetService<ILogger<MySqlUnitOfWork<TDbContext>>>()
            , sp.GetService<ICapPublisher>()
         ), IUnitOfWork where TDbContext : DbContext
{
}
