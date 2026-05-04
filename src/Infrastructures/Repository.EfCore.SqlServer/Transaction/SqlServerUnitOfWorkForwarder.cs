using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Adnc.Infra.Repository.EfCore.SqlServer.Transaction;

public class SqlServerUnitOfWorkForwarder<TDbContext>(IServiceProvider sp) : SqlServerUnitOfWork<TDbContext>(
        sp.GetRequiredKeyedService<TDbContext>(EntityModuleMap.CurrentModule)
            , sp.GetService<ILogger<SqlServerUnitOfWork<TDbContext>>>()
            , sp.GetService<ICapPublisher>()
         ), IUnitOfWork where TDbContext : DbContext
{
}
