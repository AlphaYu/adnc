using Adnc.Infra.Repository.EfCore.Transaction;
using Microsoft.Extensions.Logging;

namespace Adnc.Infra.Repository.EfCore.SqlServer.Transaction;

public class SqlServerUnitOfWork(AdncDbContext context, ILogger<SqlServerUnitOfWork>? logger = null, IEventTransactionFactory<SqlServerUnitOfWork>? eventTransactions = null) : UnitOfWork(context, logger)
{
    protected override IDbContextTransaction GetDbContextTransaction(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, bool distributed = false)
    {
        if (distributed)
        {
            return (eventTransactions ?? throw new InvalidOperationException("SQL Server event transaction factory is not configured."))
                .BeginTransaction(AdncDbContext, isolationLevel);
        }
        else
        {
            return AdncDbContext.Database.BeginTransaction(isolationLevel);
        }
    }
}
