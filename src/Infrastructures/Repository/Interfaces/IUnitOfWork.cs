namespace Adnc.Infra.Repository;

public interface IUnitOfWork : IDisposable
{
    bool HasActiveTransaction { get; }

    [Obsolete("Use HasActiveTransaction instead.")]
    bool IsStartingUow => HasActiveTransaction;

    void BeginTransaction(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, bool distributed = false);

    void Rollback();

    void Commit();

    Task RollbackAsync(CancellationToken cancellationToken = default);

    Task CommitAsync(CancellationToken cancellationToken = default);
}
