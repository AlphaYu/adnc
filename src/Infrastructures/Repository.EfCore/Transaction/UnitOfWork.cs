using Microsoft.Extensions.Logging;

namespace Adnc.Infra.Repository.EfCore.Transaction;

public abstract class UnitOfWork : IUnitOfWork
{
    private bool? _previousAutoSavepointsEnabled;
    private bool _saveChangesFailed;
    private bool _disposed;

    protected AdncDbContext AdncDbContext { get; init; }

    protected IDbContextTransaction? DbTransaction { get; set; }

    private ILogger<UnitOfWork>? Logger { get; }

    protected UnitOfWork(AdncDbContext context, ILogger<UnitOfWork>? logger)
    {
        AdncDbContext = context ?? throw new ArgumentNullException(nameof(context));
        Logger = logger;
        context.SaveChangesFailed += OnSaveChangesFailed;
    }

    public bool HasActiveTransaction => AdncDbContext.Database.CurrentTransaction is not null;

    [Obsolete("Use HasActiveTransaction instead.")]
    public bool IsStartingUow => HasActiveTransaction;

    public void BeginTransaction(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, bool distributed = false)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (DbTransaction is not null || AdncDbContext.Database.CurrentTransaction is not null)
        {
            throw new InvalidDataException($"UnitOfWork Error,{AdncDbContext.Database.CurrentTransaction}");
        }
        else
        {
            if (distributed)
            {
                _previousAutoSavepointsEnabled = AdncDbContext.Database.AutoSavepointsEnabled;
                AdncDbContext.Database.AutoSavepointsEnabled = false;
            }

            try
            {
                DbTransaction = GetDbContextTransaction(isolationLevel, distributed);
            }
            catch
            {
                RestoreSavepoints();
                throw;
            }
            Logger?.LogDebug("Begin Transaction, transactionId:{transactionId}, IsolationLevel:{IsolationLevel}, Distributed:{Distributed}", DbTransaction.TransactionId, isolationLevel, distributed);
        }
    }

    public void Commit()
    {
        if (DbTransaction is null)
        {
            throw new InvalidDataException($"{nameof(DbTransaction)} is null");
        }
        EnsureSaveChangesSucceeded();
        try
        {
            DbTransaction.Commit();
        }
        catch (Exception exception)
        {
            if (!HasActiveTransaction)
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
        Logger?.LogDebug("Commit Transaction, transactionId:{transactionId}", transactionId);
    }

    public async Task CommitAsync(CancellationToken cancellationToken = default)
    {
        if (DbTransaction is null)
        {
            throw new InvalidDataException($"{nameof(DbTransaction)} is null");
        }
        EnsureSaveChangesSucceeded();
        try
        {
            await DbTransaction.CommitAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            if (!HasActiveTransaction)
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
        Logger?.LogDebug("CommitAsync Transaction, transactionId:{transactionId}", transactionId);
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
                Logger?.LogDebug("Rollback Transaction, transactionId:{transactionId}", DbTransaction.TransactionId);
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
                Logger?.LogDebug("RollbackAsync Transaction, transactionId:{transactionId}", DbTransaction.TransactionId);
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
            AdncDbContext.SaveChangesFailed -= OnSaveChangesFailed;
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

        _saveChangesFailed = false;
    }

    private void OnSaveChangesFailed(object? sender, SaveChangesFailedEventArgs eventArgs)
    {
        if (DbTransaction is not null
            && (!AdncDbContext.Database.AutoSavepointsEnabled || !DbTransaction.SupportsSavepoints))
        {
            _saveChangesFailed = true;
        }
    }

    private void EnsureSaveChangesSucceeded()
    {
        if (_saveChangesFailed)
        {
            throw new InvalidOperationException("The unit of work cannot commit because SaveChanges failed. Roll back the unit of work before continuing.");
        }
    }
}
