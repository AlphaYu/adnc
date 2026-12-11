using System.Data;
using Adnc.Infra.Repository.EfCore.Transaction;
using Microsoft.EntityFrameworkCore.Storage;

namespace Adnc.Infra.Repository.EfCore.SqlServer.Transaction;

public sealed class SqlServerCapEventTransactionFactory(ICapPublisher? publisher = null) : IEventTransactionFactory<SqlServerUnitOfWork>
{
    public IDbContextTransaction BeginTransaction(AdncDbContext context, IsolationLevel isolationLevel)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.Database.CurrentTransaction is not null)
        {
            throw new InvalidOperationException("The DbContext already has an active transaction.");
        }
        var capPublisher = publisher ?? throw new InvalidOperationException("CAP publisher is not configured for SQL Server event transactions.");
        var previous = capPublisher.Transaction;
        if (previous?.DbTransaction is not null)
        {
            throw new InvalidOperationException("A CAP event transaction is already active.");
        }

        try
        {
            return context.Database.BeginTransaction(isolationLevel, capPublisher, false);
        }
        catch (Exception exception)
        {
            capPublisher.Transaction = previous;
            try
            {
                context.Database.CurrentTransaction?.Dispose();
            }
            catch (Exception cleanupException)
            {
                throw new AggregateException(exception, cleanupException);
            }
            throw;
        }
    }
}
