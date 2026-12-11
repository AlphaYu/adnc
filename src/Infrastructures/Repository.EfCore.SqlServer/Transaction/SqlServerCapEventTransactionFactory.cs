using System.Data;
using Adnc.Infra.Repository.EfCore.Transaction;
using Microsoft.EntityFrameworkCore.Storage;

namespace Adnc.Infra.Repository.EfCore.SqlServer.Transaction;

public sealed class SqlServerCapEventTransactionFactory(ICapPublisher? publisher = null) : IEventTransactionFactory<SqlServerUnitOfWork>
{
    public IDbContextTransaction BeginTransaction(AdncDbContext context, IsolationLevel isolationLevel)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.Database.BeginTransaction(isolationLevel,
            publisher ?? throw new InvalidOperationException("CAP publisher is not configured for SQL Server event transactions."), false);
    }
}
