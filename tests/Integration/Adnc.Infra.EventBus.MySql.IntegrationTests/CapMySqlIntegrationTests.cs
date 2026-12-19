using Adnc.Infra.EventBus;
using Adnc.Infra.Repository;
using Adnc.Infra.Repository.EfCore;
using Adnc.Infra.Repository.EfCore.MySql.Transaction;
using DotNetCore.CAP;
using DotNetCore.CAP.Internal;
using DotNetCore.CAP.Persistence;
using DotNetCore.CAP.Transport;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MySqlConnector;

namespace Adnc.Infra.EventBus.MySql.IntegrationTests;

public sealed class CapMySqlIntegrationTests : IAsyncLifetime
{
    private const string ConnectionVariable = "ADNC_MYSQL_TEST_CONNECTION_STRING";
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private ServiceProvider? _services;
    private string _connectionString = string.Empty;
    private bool _tablesOwned;

    private string BusinessTable => $"adnc_cap_business_{_suffix}";
    private string TablePrefix => $"adnc_cap_test_{_suffix}";
    private string PublishedTable => $"{TablePrefix}.published";
    private string ReceivedTable => $"{TablePrefix}.received";
    private string LockTable => $"{TablePrefix}.lock";

    public async Task InitializeAsync()
    {
        _connectionString = Environment.GetEnvironmentVariable(ConnectionVariable)
            ?? throw new InvalidOperationException($"Set {ConnectionVariable} to run CAP MySQL integration tests.");
        EnsureDedicatedDatabase(_connectionString);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddCapModule([], options =>
        {
            options.UseMySql(mysql =>
            {
                mysql.ConnectionString = _connectionString;
                mysql.TableNamePrefix = TablePrefix;
            });
            services.AddEfCoreMySqlModule(_connectionString, typeof(BusinessEntity).Assembly, _ => { }, _ => { });
            services.AddScoped<AdncDbContext>(_ =>
            {
                var options = new DbContextOptionsBuilder<BusinessContext>()
                    .UseMySql(_connectionString, ServerVersion.AutoDetect(_connectionString))
                    .ReplaceService<IModelCacheKeyFactory, BusinessModelCacheKeyFactory>()
                    .Options;
                return new BusinessContext(options, BusinessTable);
            });
        });
        services.Replace(ServiceDescriptor.Singleton<IDispatcher, RecordingDispatcher>());
        _services = services.BuildServiceProvider();

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        foreach (var table in new[] { BusinessTable, PublishedTable, ReceivedTable, LockTable })
        {
            await using var check = connection.CreateCommand();
            check.CommandText = "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = DATABASE() AND table_name = @name";
            check.Parameters.AddWithValue("@name", table);
            if (Convert.ToInt64(await check.ExecuteScalarAsync()) != 0)
            {
                throw new InvalidOperationException($"Refusing to overwrite existing test table '{table}'.");
            }
        }

        _tablesOwned = true;
        try
        {
            await using var create = connection.CreateCommand();
            create.CommandText = $"CREATE TABLE `{BusinessTable}` (`Id` BIGINT NOT NULL PRIMARY KEY, `Name` VARCHAR(100) NOT NULL) ENGINE=InnoDB";
            await create.ExecuteNonQueryAsync();
            await _services.GetRequiredService<IStorageInitializer>().InitializeAsync(CancellationToken.None);
        }
        catch
        {
            await CleanupAsync();
            throw;
        }
    }

    public async Task DisposeAsync()
    {
        try
        {
            await CleanupAsync();
        }
        finally
        {
            if (_services is not null)
            {
                await _services.DisposeAsync();
            }
        }
    }

    [MySqlFact]
    public async Task Commit_persists_business_data_and_cap_message_together()
    {
        await RunTransactionAsync(commit: true);
    }

    [MySqlFact]
    public async Task Rollback_discards_business_data_and_cap_message_together()
    {
        await RunTransactionAsync(commit: false);
    }

    [MySqlFact]
    public async Task Database_error_followed_by_rollback_discards_both_writes()
    {
        await RunTransactionAsync(commit: false, causeDatabaseError: true);
    }

    [MySqlFact]
    public async Task Database_error_prevents_commit_until_transaction_is_rolled_back()
    {
        var services = _services ?? throw new InvalidOperationException("The CAP test services were not initialized.");
        var capPublisher = services.GetRequiredService<ICapPublisher>();
        var publisher = services.GetRequiredService<IEventPublisher>();
        using var scope = services.CreateScope();
        var context = (BusinessContext)scope.ServiceProvider.GetRequiredService<AdncDbContext>();
        var unit = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var id = Random.Shared.NextInt64(1, long.MaxValue);

        unit.BeginTransaction(distributed: true);
        context.Add(new BusinessEntity { Id = id, Name = "save-failure" });
        await context.SaveChangesAsync();
        await publisher.PublishAsync(new TestEvent(id, "save-failure"));

        context.ChangeTracker.Clear();
        context.Add(new BusinessEntity { Id = id, Name = "duplicate" });
        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());

        var commitException = await Assert.ThrowsAsync<InvalidOperationException>(
            () => unit.CommitAsync());
        Assert.Contains("SaveChanges failed", commitException.Message, StringComparison.Ordinal);
        Assert.True(unit.IsStartingUow);
        Assert.NotNull(context.Database.CurrentTransaction);
        Assert.NotNull(capPublisher.Transaction?.DbTransaction);

        await unit.RollbackAsync();

        Assert.False(unit.IsStartingUow);
        Assert.Null(context.Database.CurrentTransaction);
        Assert.Null(capPublisher.Transaction?.DbTransaction);
        Assert.Equal(0, await CountAsync(BusinessTable));
        Assert.Equal(0, await CountAsync(PublishedTable));
    }

    [MySqlFact]
    public async Task Same_scope_can_rollback_then_commit_and_publish_without_an_active_transaction()
    {
        var services = _services ?? throw new InvalidOperationException("The CAP test services were not initialized.");
        var dispatcher = (RecordingDispatcher)services.GetRequiredService<IDispatcher>();
        var capPublisher = services.GetRequiredService<ICapPublisher>();
        var publisher = services.GetRequiredService<IEventPublisher>();
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AdncDbContext>();
        var unit = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var rolledBackId = Random.Shared.NextInt64(1, long.MaxValue);
        var committedId = Random.Shared.NextInt64(1, long.MaxValue);

        unit.BeginTransaction(distributed: true);
        context.Add(new BusinessEntity { Id = rolledBackId, Name = "rollback" });
        await context.SaveChangesAsync();
        await publisher.PublishAsync(new TestEvent(rolledBackId, "rollback"));
        await unit.RollbackAsync();
        Assert.Null(context.Database.CurrentTransaction);
        Assert.Null(capPublisher.Transaction?.DbTransaction);

        unit.BeginTransaction(distributed: true);
        context.Add(new BusinessEntity { Id = committedId, Name = "commit" });
        await context.SaveChangesAsync();
        await publisher.PublishAsync(new TestEvent(committedId, "commit"));
        await unit.CommitAsync();
        Assert.Null(context.Database.CurrentTransaction);
        Assert.Null(capPublisher.Transaction?.DbTransaction);

        await publisher.PublishAsync(new TestEvent(committedId, "outside"));
        Assert.Equal(1, await CountAsync(BusinessTable));
        Assert.Equal(2, await CountAsync(PublishedTable));
        Assert.Equal(2, dispatcher.Published.Count);
    }

    [MySqlFact]
    public async Task Dispatch_failure_after_commit_preserves_committed_outbox_and_cleans_up_transaction()
    {
        var services = _services ?? throw new InvalidOperationException("The CAP test services were not initialized.");
        var dispatcher = (RecordingDispatcher)services.GetRequiredService<IDispatcher>();
        var publisher = services.GetRequiredService<IEventPublisher>();
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AdncDbContext>();
        var unit = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var id = Random.Shared.NextInt64(1, long.MaxValue);
        unit.BeginTransaction(distributed: true);
        context.Add(new BusinessEntity { Id = id, Name = "dispatch-failure" });
        await context.SaveChangesAsync();
        await publisher.PublishAsync(new TestEvent(id, "dispatch-failure"));
        dispatcher.FailPublish = true;

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => unit.CommitAsync());
        Assert.Equal("Dispatch failed", exception.Message);
        Assert.False(unit.IsStartingUow);
        Assert.Null(services.GetRequiredService<ICapPublisher>().Transaction?.DbTransaction);

        Assert.Null(context.Database.CurrentTransaction);
        Assert.True(context.Database.AutoSavepointsEnabled);
        Assert.Equal(1, await CountAsync(BusinessTable));
        Assert.Equal(1, await CountAsync(PublishedTable));
        unit.BeginTransaction();
        await unit.RollbackAsync();
    }

    private async Task RunTransactionAsync(bool commit, bool causeDatabaseError = false)
    {
        var services = _services ?? throw new InvalidOperationException("The CAP test services were not initialized.");
        var dispatcher = (RecordingDispatcher)services.GetRequiredService<IDispatcher>();
        var capPublisher = services.GetRequiredService<ICapPublisher>();
        var publisher = services.GetRequiredService<IEventPublisher>();
        var token = Guid.NewGuid().ToString("N");
        var id = Random.Shared.NextInt64(1, long.MaxValue);
        using var scope = services.CreateScope();
        await using (var context = (BusinessContext)scope.ServiceProvider.GetRequiredService<AdncDbContext>())
        {
            using var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            unitOfWork.BeginTransaction(distributed: true);
            context.Add(new BusinessEntity { Id = id, Name = token });
            await context.SaveChangesAsync();
            await publisher.PublishAsync(new TestEvent(id, token));

            Assert.False(capPublisher.Transaction!.AutoCommit);
            var capTransaction = Assert.IsAssignableFrom<IDbContextTransaction>(capPublisher.Transaction.DbTransaction);
            Assert.Same(context.Database.CurrentTransaction!.GetDbTransaction(), capTransaction.GetDbTransaction());
            Assert.Equal(1, await CountInTransactionAsync(context, BusinessTable));
            Assert.Equal(1, await CountInTransactionAsync(context, PublishedTable));
            await AssertMessageAsync(context, token);
            Assert.Equal(0, await CountAsync(BusinessTable));
            Assert.Equal(0, await CountAsync(PublishedTable));
            Assert.Empty(dispatcher.Published);

            if (causeDatabaseError)
            {
                context.ChangeTracker.Clear();
                context.Add(new BusinessEntity { Id = id, Name = "duplicate" });
                await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
            }

            if (commit)
            {
                await unitOfWork.CommitAsync();
            }
            else
            {
                await unitOfWork.RollbackAsync();
            }
        }

        Assert.Equal(commit ? 1 : 0, await CountAsync(BusinessTable));
        Assert.Equal(commit ? 1 : 0, await CountAsync(PublishedTable));
        Assert.Equal(commit ? 1 : 0, dispatcher.Published.Count);
        if (commit)
        {
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();
            await using var businessCommand = connection.CreateCommand();
            businessCommand.CommandText = $"SELECT `Name` FROM `{BusinessTable}` WHERE `Id` = @id";
            businessCommand.Parameters.AddWithValue("@id", id);
            Assert.Equal(token, await businessCommand.ExecuteScalarAsync());
            await using var command = connection.CreateCommand();
            command.CommandText = $"SELECT `Name`, `Content` FROM `{PublishedTable}`";
            await using var reader = await command.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());
            Assert.Equal(nameof(TestEvent), reader.GetString(0));
            Assert.Contains(token, reader.GetString(1), StringComparison.Ordinal);
            Assert.False(await reader.ReadAsync());
        }
    }

    private static async Task<long> CountInTransactionAsync(BusinessContext context, string table)
    {
        await using var command = context.Database.GetDbConnection().CreateCommand();
        command.Transaction = context.Database.CurrentTransaction!.GetDbTransaction();
        command.CommandText = $"SELECT COUNT(*) FROM `{table}`";
        return Convert.ToInt64(await command.ExecuteScalarAsync());
    }

    private async Task AssertMessageAsync(BusinessContext context, string token)
    {
        await using var command = context.Database.GetDbConnection().CreateCommand();
        command.Transaction = context.Database.CurrentTransaction!.GetDbTransaction();
        command.CommandText = $"SELECT `Name`, `Content` FROM `{PublishedTable}`";
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.Equal(nameof(TestEvent), reader.GetString(0));
        Assert.Contains(token, reader.GetString(1), StringComparison.Ordinal);
        Assert.False(await reader.ReadAsync());
    }

    private async Task<long> CountAsync(string table)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM `{table}`";
        return Convert.ToInt64(await command.ExecuteScalarAsync());
    }

    private async Task CleanupAsync()
    {
        if (!_tablesOwned)
        {
            return;
        }

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        foreach (var table in new[] { BusinessTable, PublishedTable, ReceivedTable, LockTable })
        {
            await using var command = connection.CreateCommand();
            command.CommandText = $"DROP TABLE IF EXISTS `{table}`";
            await command.ExecuteNonQueryAsync();
        }

        _tablesOwned = false;
    }

    internal static void EnsureDedicatedDatabase(string connectionString)
    {
        var database = new MySqlConnectionStringBuilder(connectionString).Database;
        if (!string.Equals(database, "adnc_infra_efcore_mysql_tests", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("CAP tests require the dedicated 'adnc_infra_efcore_mysql_tests' database.");
        }
    }
}

public sealed class MySqlFactAttribute : FactAttribute
{
    public MySqlFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ADNC_MYSQL_TEST_CONNECTION_STRING")))
        {
            Skip = "Set ADNC_MYSQL_TEST_CONNECTION_STRING to run CAP MySQL integration tests.";
        }
    }
}

public sealed class BusinessContext(DbContextOptions<BusinessContext> options, string tableName)
    : AdncDbContext(options, new NullModelConfigurationContributor(), new Operater())
{
    public string TableName { get; } = tableName;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BusinessEntity>(entity =>
        {
            entity.ToTable(TableName);
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
        });
    }
}

public sealed class BusinessModelCacheKeyFactory : IModelCacheKeyFactory
{
    public object Create(DbContext context, bool designTime)
        => context is BusinessContext business ? (context.GetType(), business.TableName, designTime) : (object)(context.GetType(), designTime);
}

public sealed class BusinessEntity : Entity
{
    public string Name { get; set; } = string.Empty;
}

public sealed record TestEvent(long BusinessId, string Token) : IEvent
{
    public long Id { get; set; }
    public string EventTarget { get; set; } = string.Empty;
}

internal sealed class RecordingDispatcher : IDispatcher
{
    public List<MediumMessage> Published { get; } = [];

    public bool FailPublish { get; set; }

    public ValueTask StartAsync(CancellationToken stoppingToken) => ValueTask.CompletedTask;

    public ValueTask EnqueueToPublish(MediumMessage message)
    {
        if (FailPublish)
        {
            throw new InvalidOperationException("Dispatch failed");
        }
        Published.Add(message);
        return ValueTask.CompletedTask;
    }

    public ValueTask EnqueueToExecute(MediumMessage message, ConsumerExecutorDescriptor? descriptor = null)
        => throw new NotSupportedException("Message consumption is not part of this test.");

    public Task EnqueueToScheduler(MediumMessage message, DateTime publishTime, object? transaction = null)
        => throw new NotSupportedException("Delayed publishing is not part of this test.");

    public void Dispose()
    {
    }
}
