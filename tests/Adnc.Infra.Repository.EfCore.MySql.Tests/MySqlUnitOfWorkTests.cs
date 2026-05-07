using System.Data;
using System.IO;
using Adnc.Infra.Repository.EfCore.MySql.Transaction;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;

namespace Adnc.Infra.Repository.EfCore.MySql.Tests;

public class MySqlUnitOfWorkTests
{
    [Fact]
    public void BeginTransaction_with_distributed_true_and_no_cap_publisher_throws_argument_exception()
    {
        using var dbContext = CreateDbContext();
        using var sut = new MySqlUnitOfWork<TestDbContext>(dbContext, NullLogger<MySqlUnitOfWork<TestDbContext>>.Instance);

        var ex = Assert.Throws<ArgumentException>(() => sut.BeginTransaction(distributed: true));

        Assert.Equal("CapPublisher is null", ex.Message);
    }

    [Fact]
    public void BeginTransaction_disables_auto_savepoints_and_passes_arguments_to_transaction_factory()
    {
        using var dbContext = CreateDbContext();
        using var transaction = new TestDbContextTransaction();
        using var sut = new TrackingMySqlUnitOfWork(dbContext, transaction);

        dbContext.Database.AutoSavepointsEnabled = true;

        sut.BeginTransaction(IsolationLevel.Serializable, distributed: true);

        Assert.False(dbContext.Database.AutoSavepointsEnabled);
        Assert.Equal(IsolationLevel.Serializable, sut.LastIsolationLevel);
        Assert.True(sut.LastDistributed);
    }

    [Fact]
    public async Task BeginTransaction_with_existing_current_transaction_throws_invalid_data_exception()
    {
        using var scope = CreateSqliteScope();
        using var sut = new MySqlUnitOfWork<TestDbContext>(scope.Context, NullLogger<MySqlUnitOfWork<TestDbContext>>.Instance);
        await using var transaction = await scope.Context.Database.BeginTransactionAsync();

        var ex = Assert.Throws<InvalidDataException>(() => sut.BeginTransaction());

        Assert.StartsWith("UnitOfWork Error,", ex.Message);
    }

    [Fact]
    public void IsStartingUow_without_current_transaction_returns_false()
    {
        using var scope = CreateSqliteScope();
        using var sut = new MySqlUnitOfWork<TestDbContext>(scope.Context, NullLogger<MySqlUnitOfWork<TestDbContext>>.Instance);

        Assert.False(sut.IsStartingUow);
    }

    [Fact]
    public async Task IsStartingUow_with_current_transaction_returns_true()
    {
        using var scope = CreateSqliteScope();
        using var sut = new MySqlUnitOfWork<TestDbContext>(scope.Context, NullLogger<MySqlUnitOfWork<TestDbContext>>.Instance);
        await using var transaction = await scope.Context.Database.BeginTransactionAsync();

        Assert.True(sut.IsStartingUow);
    }

    [Fact]
    public void Commit_without_active_transaction_throws_invalid_data_exception()
    {
        using var sut = new MySqlUnitOfWork<TestDbContext>(CreateDbContext(), NullLogger<MySqlUnitOfWork<TestDbContext>>.Instance);

        var ex = Assert.Throws<InvalidDataException>(() => sut.Commit());

        Assert.Equal("DbTransaction is null", ex.Message);
    }

    [Fact]
    public async Task CommitAsync_without_active_transaction_throws_invalid_data_exception()
    {
        using var sut = new MySqlUnitOfWork<TestDbContext>(CreateDbContext(), NullLogger<MySqlUnitOfWork<TestDbContext>>.Instance);

        var ex = await Assert.ThrowsAsync<InvalidDataException>(() => sut.CommitAsync());

        Assert.Equal("DbTransaction is null", ex.Message);
    }

    [Fact]
    public void Rollback_without_active_transaction_throws_invalid_data_exception()
    {
        using var sut = new MySqlUnitOfWork<TestDbContext>(CreateDbContext(), NullLogger<MySqlUnitOfWork<TestDbContext>>.Instance);

        var ex = Assert.Throws<InvalidDataException>(() => sut.Rollback());

        Assert.Equal("DbTransaction is null", ex.Message);
    }

    [Fact]
    public async Task RollbackAsync_without_active_transaction_throws_invalid_data_exception()
    {
        using var sut = new MySqlUnitOfWork<TestDbContext>(CreateDbContext(), NullLogger<MySqlUnitOfWork<TestDbContext>>.Instance);

        var ex = await Assert.ThrowsAsync<InvalidDataException>(() => sut.RollbackAsync());

        Assert.Equal("DbTransaction is null", ex.Message);
    }

    [Fact]
    public void Commit_after_begin_transaction_commits_underlying_transaction()
    {
        using var dbContext = CreateDbContext();
        using var transaction = new TestDbContextTransaction();
        using var sut = new TrackingMySqlUnitOfWork(dbContext, transaction);

        sut.BeginTransaction();
        sut.Commit();

        Assert.Equal(1, transaction.CommitCount);
    }

    [Fact]
    public async Task CommitAsync_after_begin_transaction_commits_underlying_transaction()
    {
        using var dbContext = CreateDbContext();
        using var transaction = new TestDbContextTransaction();
        using var sut = new TrackingMySqlUnitOfWork(dbContext, transaction);

        sut.BeginTransaction();
        await sut.CommitAsync();

        Assert.Equal(1, transaction.CommitAsyncCount);
    }

    [Fact]
    public void Rollback_after_begin_transaction_rolls_back_underlying_transaction()
    {
        using var dbContext = CreateDbContext();
        using var transaction = new TestDbContextTransaction();
        using var sut = new TrackingMySqlUnitOfWork(dbContext, transaction);

        sut.BeginTransaction();
        sut.Rollback();

        Assert.Equal(1, transaction.RollbackCount);
    }

    [Fact]
    public async Task RollbackAsync_after_begin_transaction_rolls_back_underlying_transaction()
    {
        using var dbContext = CreateDbContext();
        using var transaction = new TestDbContextTransaction();
        using var sut = new TrackingMySqlUnitOfWork(dbContext, transaction);

        sut.BeginTransaction();
        await sut.RollbackAsync();

        Assert.Equal(1, transaction.RollbackAsyncCount);
    }

    [Fact]
    public void Dispose_after_begin_transaction_disposes_underlying_transaction()
    {
        using var dbContext = CreateDbContext();
        var transaction = new TestDbContextTransaction();
        var sut = new TrackingMySqlUnitOfWork(dbContext, transaction);

        sut.BeginTransaction();
        sut.Dispose();

        Assert.Equal(1, transaction.DisposeCount);
    }

    private static TestDbContext CreateDbContext()
        => new(
            new DbContextOptionsBuilder<TestDbContext>()
                .UseMySql(TestDefaults.MySqlConnectionString, new MySqlServerVersion(new Version(8, 0, 36)))
                .Options);

    private static SqliteTestDbContextScope CreateSqliteScope()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();

        var context = new TestDbContext(
            new DbContextOptionsBuilder<TestDbContext>()
                .UseSqlite(connection)
                .Options);

        return new SqliteTestDbContextScope(connection, context);
    }
}

public sealed class TestDbContext(DbContextOptions<TestDbContext> options) : DbContext(options);

internal sealed class SqliteTestDbContextScope(SqliteConnection connection, TestDbContext context) : IDisposable
{
    public TestDbContext Context { get; } = context;

    public void Dispose()
    {
        Context.Dispose();
        connection.Dispose();
    }
}

internal sealed class TrackingMySqlUnitOfWork(TestDbContext context, TestDbContextTransaction transaction)
    : MySqlUnitOfWork<TestDbContext>(context, NullLogger<MySqlUnitOfWork<TestDbContext>>.Instance)
{
    private readonly TestDbContextTransaction _transaction = transaction;

    public IsolationLevel LastIsolationLevel { get; private set; }

    public bool LastDistributed { get; private set; }

    protected override IDbContextTransaction GetDbContextTransaction(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, bool distributed = false)
    {
        LastIsolationLevel = isolationLevel;
        LastDistributed = distributed;
        return _transaction;
    }
}

internal sealed class TestDbContextTransaction : IDbContextTransaction
{
    public Guid TransactionId { get; } = Guid.NewGuid();

    public int CommitCount { get; private set; }

    public int CommitAsyncCount { get; private set; }

    public int RollbackCount { get; private set; }

    public int RollbackAsyncCount { get; private set; }

    public int DisposeCount { get; private set; }

    public bool SupportsSavepoints => true;

    public void Commit() => CommitCount++;

    public Task CommitAsync(CancellationToken cancellationToken = default)
    {
        CommitAsyncCount++;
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
        return Task.CompletedTask;
    }

    public void RollbackToSavepoint(string name)
    {
    }

    public Task RollbackToSavepointAsync(string name, CancellationToken cancellationToken = default) => Task.CompletedTask;
}
