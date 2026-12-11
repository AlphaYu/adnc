using Microsoft.Extensions.Logging;

namespace Adnc.Infra.Repository.EfCore.Transaction;

public abstract class UnitOfWork(AdncDbContext context, ILogger<UnitOfWork>? logger) : IUnitOfWork
{
    private bool? _previousAutoSavepointsEnabled;
    private bool _disposed;

    protected AdncDbContext AdncDbContext { get; init; } = context ?? throw new ArgumentNullException(nameof(context));

    protected IDbContextTransaction? DbTransaction { get; set; }

    public bool IsStartingUow => AdncDbContext.Database.CurrentTransaction is not null;

    public void BeginTransaction(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, bool distributed = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (DbTransaction is not null || AdncDbContext.Database.CurrentTransaction is not null)
        {
            throw new InvalidDataException($"UnitOfWork Error,{AdncDbContext.Database.CurrentTransaction}");
        }
        else
        {
            _previousAutoSavepointsEnabled = AdncDbContext.Database.AutoSavepointsEnabled;
            AdncDbContext.Database.AutoSavepointsEnabled = false;
            try
            {
                DbTransaction = GetDbContextTransaction(isolationLevel, distributed);
            }
            catch
            {
                RestoreSavepoints();
                throw;
            }
            logger?.LogDebug("Begin Transaction, transactionId:{transactionId}, IsolationLevel:{IsolationLevel}, Distributed:{Distributed}", DbTransaction.TransactionId, isolationLevel, distributed);
        }
    }

    public void Commit()
    {
        if (DbTransaction is null)
        {
            throw new InvalidDataException($"{nameof(DbTransaction)} is null");
        }
        else
        {
            try
            {
                DbTransaction.Commit();
            }
            catch (Exception exception)
            {
                if (!IsStartingUow)
                {
                    try
                    {
                        DisposeTransaction();
                    }
                    catch (Exception cleanupException)
                    {
                        throw new AggregateException(exception, cleanupException);
                    }
                }
                throw;
            }
            var transactionId = DbTransaction.TransactionId;
            DisposeTransaction();
            logger?.LogDebug("Commit Transaction, transactionId:{transactionId}", transactionId);
        }
    }

    public async Task CommitAsync(CancellationToken cancellationToken = default)
    {
        if (DbTransaction is null)
        {
            throw new InvalidDataException($"{nameof(DbTransaction)} is null");
        }
        else
        {
            try
            {
                await DbTransaction.CommitAsync(cancellationToken);
            }
            catch (Exception exception)
            {
                if (!IsStartingUow)
                {
                    try
                    {
                        await DisposeTransactionAsync();
                    }
                    catch (Exception cleanupException)
                    {
                        throw new AggregateException(exception, cleanupException);
                    }
                }
                throw;
            }
            var transactionId = DbTransaction.TransactionId;
            await DisposeTransactionAsync();
            logger?.LogDebug("CommitAsync Transaction, transactionId:{transactionId}", transactionId);
        }
    }

    public void Rollback()
    {
        if (DbTransaction is null)
        {
            throw new InvalidDataException($"{nameof(DbTransaction)} is null");
        }
        else
        {
            try
            {
                DbTransaction.Rollback();
                logger?.LogDebug("Rollback Transaction, transactionId:{transactionId}", DbTransaction.TransactionId);
            }
            catch (Exception exception)
            {
                try
                {
                    DisposeTransaction();
                }
                catch (Exception cleanupException)
                {
                    throw new AggregateException(exception, cleanupException);
                }
                throw;
            }
            DisposeTransaction();
        }
    }

    public async Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        if (DbTransaction is null)
        {
            throw new InvalidDataException($"{nameof(DbTransaction)} is null");
        }
        else
        {
            try
            {
                await DbTransaction.RollbackAsync(cancellationToken);
                logger?.LogDebug("RollbackAsync Transaction, transactionId:{transactionId}", DbTransaction.TransactionId);
            }
            catch (Exception exception)
            {
                try
                {
                    await DisposeTransactionAsync();
                }
                catch (Exception cleanupException)
                {
                    throw new AggregateException(exception, cleanupException);
                }
                throw;
            }
            await DisposeTransactionAsync();
        }
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected abstract IDbContextTransaction GetDbContextTransaction(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, bool distributed = false);

    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _disposed = true;
            DisposeTransaction();
        }
    }

    private void DisposeTransaction()
    {
        var transaction = DbTransaction;
        DbTransaction = null;
        try
        {
            transaction?.Dispose();
        }
        finally
        {
            RestoreSavepoints();
        }
    }

    private async Task DisposeTransactionAsync()
    {
        var transaction = DbTransaction;
        DbTransaction = null;
        try
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
        finally
        {
            RestoreSavepoints();
        }
    }

    private void RestoreSavepoints()
    {
        if (_previousAutoSavepointsEnabled is bool previous)
        {
            AdncDbContext.Database.AutoSavepointsEnabled = previous;
            _previousAutoSavepointsEnabled = null;
        }
    }
}
