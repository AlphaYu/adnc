using Adnc.Infra.Repository.EfCore.Transaction;
using Microsoft.Extensions.Logging;

namespace Adnc.Infra.Repository.EfCore.MySql.Transaction;

public class MySqlUnitOfWork(AdncDbContext context, ILogger<MySqlUnitOfWork>? logger = null, IEventTransactionFactory<MySqlUnitOfWork>? eventTransactions = null) : UnitOfWork(context, logger)
{
    protected override IDbContextTransaction GetDbContextTransaction(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, bool distributed = false)
    {
        if (distributed)
        {
            return (eventTransactions ?? throw new InvalidOperationException("MySQL event transaction factory is not configured."))
                .BeginTransaction(AdncDbContext, isolationLevel);
        }
        else
        {
            return AdncDbContext.Database.BeginTransaction(isolationLevel);
        }
    }
}
