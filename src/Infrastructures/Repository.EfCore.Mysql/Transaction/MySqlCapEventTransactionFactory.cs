using System.Data;
using Adnc.Infra.Repository.EfCore.Transaction;
using Microsoft.EntityFrameworkCore.Storage;

namespace Adnc.Infra.Repository.EfCore.MySql.Transaction;

public sealed class MySqlCapEventTransactionFactory(ICapPublisher? publisher = null) : IEventTransactionFactory<MySqlUnitOfWork>
{
    public IDbContextTransaction BeginTransaction(AdncDbContext context, IsolationLevel isolationLevel)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.Database.BeginTransaction(isolationLevel,
            publisher ?? throw new InvalidOperationException("CAP publisher is not configured for MySQL event transactions."), false);
    }
}
