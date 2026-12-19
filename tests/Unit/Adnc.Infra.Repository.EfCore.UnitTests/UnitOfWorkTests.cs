using System.Data;
using System.IO;
using Adnc.Infra.Repository.EfCore;
using Adnc.Infra.Repository.EfCore.Transaction;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging.Abstractions;

namespace Adnc.Infra.Repository.EfCore.UnitTests;

public class UnitOfWorkTests
{
    [Fact]
    public void BeginTransaction_disables_auto_savepoints_and_passes_arguments_to_transaction_factory()
    {
        using var dbContext = CreateDbContext();
        using var transaction = new TestDbContextTransaction();
        using var sut = new TrackingUnitOfWork(dbContext, transaction);

        dbContext.Database.AutoSavepointsEnabled = true;

        sut.BeginTransaction(IsolationLevel.Serializable, distributed: true);

        Assert.False(dbContext.Database.AutoSavepointsEnabled);
        Assert.Equal(IsolationLevel.Serializable, sut.LastIsolationLevel);
        Assert.True(sut.LastDistributed);
    }

    [Fact]
    public void BeginTransaction_keeps_auto_savepoints_for_local_transactions()
    {
        using var dbContext = CreateDbContext();
        using var transaction = new TestDbContextTransaction();
        using var sut = new TrackingUnitOfWork(dbContext, transaction);

        dbContext.Database.AutoSavepointsEnabled = true;

        sut.BeginTransaction();

        Assert.True(dbContext.Database.AutoSavepointsEnabled);
        Assert.False(sut.LastDistributed);
    }

    [Fact]
    public async Task BeginTransaction_with_existing_current_transaction_throws_invalid_data_exception()
    {
        using var scope = CreateSqliteScope();
        using var sut = new TrackingUnitOfWork(scope.Context, new TestDbContextTransaction());
        await using var transaction = await scope.Context.Database.BeginTransactionAsync();

        var ex = Assert.Throws<InvalidDataException>(() => sut.BeginTransaction());

        Assert.StartsWith("UnitOfWork Error,", ex.Message);
    }

    [Fact]
    public void IsStartingUow_without_current_transaction_returns_false()
    {
        using var scope = CreateSqliteScope();
        using var sut = new TrackingUnitOfWork(scope.Context, new TestDbContextTransaction());

        Assert.False(sut.IsStartingUow);
    }

    [Fact]
    public async Task IsStartingUow_with_current_transaction_returns_true()
    {
        using var scope = CreateSqliteScope();
        using var sut = new TrackingUnitOfWork(scope.Context, new TestDbContextTransaction());
        await using var transaction = await scope.Context.Database.BeginTransactionAsync();

        Assert.True(sut.IsStartingUow);
    }

    [Fact]
    public void Commit_without_active_transaction_throws_invalid_data_exception()
    {
        using var sut = new TrackingUnitOfWork(CreateDbContext(), new TestDbContextTransaction());

        var ex = Assert.Throws<InvalidDataException>(() => sut.Commit());

        Assert.Equal("DbTransaction is null", ex.Message);
    }

    [Fact]
    public async Task CommitAsync_without_active_transaction_throws_invalid_data_exception()
    {
        using var sut = new TrackingUnitOfWork(CreateDbContext(), new TestDbContextTransaction());

        var ex = await Assert.ThrowsAsync<InvalidDataException>(() => sut.CommitAsync());

        Assert.Equal("DbTransaction is null", ex.Message);
    }

    [Fact]
    public void Rollback_without_active_transaction_throws_invalid_data_exception()
    {
        using var sut = new TrackingUnitOfWork(CreateDbContext(), new TestDbContextTransaction());

        var ex = Assert.Throws<InvalidDataException>(() => sut.Rollback());

        Assert.Equal("DbTransaction is null", ex.Message);
    }

    [Fact]
    public async Task RollbackAsync_without_active_transaction_throws_invalid_data_exception()
    {
        using var sut = new TrackingUnitOfWork(CreateDbContext(), new TestDbContextTransaction());

        var ex = await Assert.ThrowsAsync<InvalidDataException>(() => sut.RollbackAsync());

        Assert.Equal("DbTransaction is null", ex.Message);
    }

    [Fact]
    public void Commit_after_begin_transaction_commits_underlying_transaction()
    {
        using var dbContext = CreateDbContext();
        using var transaction = new TestDbContextTransaction();
        using var sut = new TrackingUnitOfWork(dbContext, transaction);

        sut.BeginTransaction();
        sut.Commit();

        Assert.Equal(1, transaction.CommitCount);
    }

    [Fact]
    public async Task CommitAsync_after_begin_transaction_commits_underlying_transaction()
    {
        using var dbContext = CreateDbContext();
        using var transaction = new TestDbContextTransaction();
        using var sut = new TrackingUnitOfWork(dbContext, transaction);

        sut.BeginTransaction();
        await sut.CommitAsync();

        Assert.Equal(1, transaction.CommitAsyncCount);
    }

    [Fact]
    public void Rollback_after_begin_transaction_rolls_back_underlying_transaction()
    {
        using var dbContext = CreateDbContext();
        using var transaction = new TestDbContextTransaction();
        using var sut = new TrackingUnitOfWork(dbContext, transaction);

        sut.BeginTransaction();
        sut.Rollback();

        Assert.Equal(1, transaction.RollbackCount);
    }

    [Fact]
    public async Task RollbackAsync_after_begin_transaction_rolls_back_underlying_transaction()
    {
        using var dbContext = CreateDbContext();
        using var transaction = new TestDbContextTransaction();
        using var sut = new TrackingUnitOfWork(dbContext, transaction);

        sut.BeginTransaction();
        await sut.RollbackAsync();

        Assert.Equal(1, transaction.RollbackAsyncCount);
    }

    [Fact]
    public void Dispose_after_begin_transaction_disposes_underlying_transaction()
    {
        using var dbContext = CreateDbContext();
        var transaction = new TestDbContextTransaction();
        var sut = new TrackingUnitOfWork(dbContext, transaction);

        sut.BeginTransaction();
        sut.Dispose();

        Assert.Equal(1, transaction.DisposeCount);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task Local_transaction_completion_preserves_savepoint_setting(bool initialSavepoints, bool commit)
    {
        using var scope = CreateSqliteScope();
        using var sut = new SqliteUnitOfWork(scope.Context);
        scope.Context.Database.AutoSavepointsEnabled = initialSavepoints;

        sut.BeginTransaction();
        Assert.Equal(initialSavepoints, scope.Context.Database.AutoSavepointsEnabled);
        if (commit)
        {
            await sut.CommitAsync();
        }
        else
        {
            await sut.RollbackAsync();
        }

        Assert.Null(scope.Context.Database.CurrentTransaction);
        Assert.Equal(initialSavepoints, scope.Context.Database.AutoSavepointsEnabled);
        sut.BeginTransaction();
        sut.Commit();
        Assert.Null(scope.Context.Database.CurrentTransaction);
        Assert.Equal(initialSavepoints, scope.Context.Database.AutoSavepointsEnabled);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Begin_failure_restores_savepoints(bool initialSavepoints)
    {
        using var dbContext = CreateDbContext();
        using var sut = new FailingBeginUnitOfWork(dbContext);
        dbContext.Database.AutoSavepointsEnabled = initialSavepoints;

        Assert.Throws<InvalidOperationException>(() => sut.BeginTransaction());
        Assert.Equal(initialSavepoints, dbContext.Database.AutoSavepointsEnabled);
    }

    [Fact]
    public void Disposing_uncommitted_transaction_restores_savepoints()
    {
        using var scope = CreateSqliteScope();
        var sut = new SqliteUnitOfWork(scope.Context);
        sut.BeginTransaction();
        sut.Dispose();
        sut.Dispose();
        Assert.True(scope.Context.Database.AutoSavepointsEnabled);
        Assert.Null(scope.Context.Database.CurrentTransaction);
        Assert.Throws<ObjectDisposedException>(() => sut.BeginTransaction());
    }

    [Fact]
    public async Task Rollback_failure_still_disposes_and_restores_savepoints()
    {
        using var dbContext = CreateDbContext();
        var transaction = new TestDbContextTransaction { ThrowOnRollback = true };
        using var sut = new TrackingUnitOfWork(dbContext, transaction);
        sut.BeginTransaction();
        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.RollbackAsync());
        Assert.Equal(1, transaction.DisposeCount);
        Assert.True(dbContext.Database.AutoSavepointsEnabled);
        await Assert.ThrowsAsync<InvalidDataException>(() => sut.RollbackAsync());
    }

    [Fact]
    public async Task Commit_failure_without_active_database_transaction_cleans_up()
    {
        using var dbContext = CreateDbContext();
        var transaction = new TestDbContextTransaction { ThrowOnCommit = true };
        using var sut = new TrackingUnitOfWork(dbContext, transaction);
        sut.BeginTransaction();
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => sut.CommitAsync());
        Assert.Equal("commit failed", error.Message);
        Assert.Equal(1, transaction.DisposeCount);
        Assert.True(dbContext.Database.AutoSavepointsEnabled);
    }

    [Fact]
    public void Local_save_changes_failure_can_be_recovered_within_the_transaction()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        scope.Context.RepoEntities.Add(new RepoEntity { Id = 1, Name = "existing" });
        scope.Context.SaveChanges();
        using var sut = new RepositorySqliteUnitOfWork(scope.Context);
        sut.BeginTransaction();

        scope.Context.ChangeTracker.Clear();
        scope.Context.RepoEntities.Add(new RepoEntity { Id = 1, Name = "duplicate" });
        Assert.Throws<DbUpdateException>(() => scope.Context.SaveChanges());

        scope.Context.ChangeTracker.Clear();
        scope.Context.RepoEntities.Add(new RepoEntity { Id = 2, Name = "must-not-commit" });
        scope.Context.SaveChanges();
        sut.Commit();
        scope.Context.ChangeTracker.Clear();
        Assert.True(scope.Context.RepoEntities.Any(x => x.Id == 2));
    }

    [Fact]
    public async Task Local_save_changes_failure_can_be_recovered_within_the_transaction_async()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        scope.Context.RepoEntities.Add(new RepoEntity { Id = 1, Name = "existing" });
        await scope.Context.SaveChangesAsync();
        using var sut = new RepositorySqliteUnitOfWork(scope.Context);
        sut.BeginTransaction();

        scope.Context.ChangeTracker.Clear();
        scope.Context.RepoEntities.Add(new RepoEntity { Id = 1, Name = "duplicate" });
        await Assert.ThrowsAsync<DbUpdateException>(() => scope.Context.SaveChangesAsync());

        scope.Context.ChangeTracker.Clear();
        scope.Context.RepoEntities.Add(new RepoEntity { Id = 2, Name = "must-not-commit" });
        await scope.Context.SaveChangesAsync();
        await sut.CommitAsync();
        scope.Context.ChangeTracker.Clear();
        Assert.True(await scope.Context.RepoEntities.AnyAsync(x => x.Id == 2));
    }

    private static TestDbContext CreateDbContext()
        => new(new DbContextOptionsBuilder<TestDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options);

    private static SqliteTestDbContextScope CreateSqliteScope()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();

        var context = CreateDbContextWithConnection(connection);
        return new SqliteTestDbContextScope(connection, context);
    }

    private static TestDbContext CreateDbContextWithConnection(SqliteConnection connection)
        => new(new DbContextOptionsBuilder<TestDbContext>()
            .UseSqlite(connection)
            .Options);
}

public sealed class TestDbContext(DbContextOptions<TestDbContext> options)
    : AdncDbContext(options, new NullModelConfigurationContributor(), TestDefaults.CreateOperater())
{
}

internal sealed class SqliteTestDbContextScope(SqliteConnection connection, TestDbContext context) : IDisposable
{
    public TestDbContext Context { get; } = context;

    public void Dispose()
    {
        Context.Dispose();
        connection.Dispose();
    }

}

internal sealed class RepositorySqliteUnitOfWork(RepositorySqliteDbContext context)
    : UnitOfWork(context, NullLogger<UnitOfWork>.Instance)
{
    protected override IDbContextTransaction GetDbContextTransaction(
        IsolationLevel isolationLevel = IsolationLevel.ReadCommitted,
        bool distributed = false)
        => AdncDbContext.Database.BeginTransaction(isolationLevel);
}

internal sealed class TrackingUnitOfWork(TestDbContext context, TestDbContextTransaction transaction)
    : UnitOfWork(context, NullLogger<UnitOfWork>.Instance)
{
    public IsolationLevel LastIsolationLevel { get; private set; }

    public bool LastDistributed { get; private set; }

    protected override IDbContextTransaction GetDbContextTransaction(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, bool distributed = false)
    {
        LastIsolationLevel = isolationLevel;
        LastDistributed = distributed;
        return transaction;
    }
}

internal sealed class SqliteUnitOfWork(TestDbContext context) : UnitOfWork(context, NullLogger<UnitOfWork>.Instance)
{
    protected override IDbContextTransaction GetDbContextTransaction(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, bool distributed = false)
        => AdncDbContext.Database.BeginTransaction(isolationLevel);
}

internal sealed class FailingBeginUnitOfWork(TestDbContext context) : UnitOfWork(context, NullLogger<UnitOfWork>.Instance)
{
    protected override IDbContextTransaction GetDbContextTransaction(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, bool distributed = false)
        => throw new InvalidOperationException("begin failed");
}

internal sealed class TestDbContextTransaction : IDbContextTransaction
{
    public Guid TransactionId { get; } = Guid.NewGuid();

    public int CommitCount { get; private set; }

    public int CommitAsyncCount { get; private set; }

    public int RollbackCount { get; private set; }

    public int RollbackAsyncCount { get; private set; }

    public int DisposeCount { get; private set; }

    public bool ThrowOnRollback { get; init; }

    public bool ThrowOnCommit { get; init; }

    public bool SupportsSavepoints => true;

    public void Commit() => CommitCount++;

    public Task CommitAsync(CancellationToken cancellationToken = default)
    {
        CommitAsyncCount++;
        if (ThrowOnCommit)
        {
            throw new InvalidOperationException("commit failed");
        }
        return Task.CompletedTask;
    }

    public void CreateSavepoint(string name)
    {
    }

    public Task CreateSavepointAsync(string name, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public void Dispose() => DisposeCount++;

    public ValueTask DisposeAsync()
    {
        DisposeCount++;
        return ValueTask.CompletedTask;
    }

    public void ReleaseSavepoint(string name)
    {
    }

    public Task ReleaseSavepointAsync(string name, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public void Rollback() => RollbackCount++;

    public Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        RollbackAsyncCount++;
        if (ThrowOnRollback)
        {
            throw new InvalidOperationException("rollback failed");
        }
        return Task.CompletedTask;
    }

    public void RollbackToSavepoint(string name)
    {
    }

    public Task RollbackToSavepointAsync(string name, CancellationToken cancellationToken = default) => Task.CompletedTask;
}
