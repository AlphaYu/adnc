using System.Data;
using Adnc.Infra.Repository;
using Adnc.Infra.Repository.EfCore;
using Adnc.Infra.Repository.EfCore.MySql.Transaction;
using DotNetCore.CAP;
using DotNetCore.CAP.Internal;
using DotNetCore.CAP.Persistence;
using DotNetCore.CAP.Transport;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Adnc.Infra.Repository.EfCore.MySql.IntegrationTests;

[Collection(MySqlIntegrationCollection.Name)]
public sealed class MySqlProviderIntegrationTests(MySqlTestDatabaseFixture database)
{
    [MySqlIntegrationFact]
    public void MySql_unit_of_work_rejects_distributed_transactions_without_cap_publisher()
    {
        using var dbContext = database.CreateDbContext();
        using var unitOfWork = new MySqlUnitOfWork(dbContext, NullLogger<MySqlUnitOfWork>.Instance);

        var exception = Assert.Throws<InvalidOperationException>(() => unitOfWork.BeginTransaction(distributed: true));

        Assert.Equal("MySQL event transaction factory is not configured.", exception.Message);
    }

    [MySqlIntegrationFact]
    public void Cap_factory_failure_after_database_begin_releases_transaction_and_restores_savepoints()
    {
        using var dbContext = database.CreateDbContext();
        using var services = new ServiceCollection().BuildServiceProvider();
        var publisher = new TestCapPublisher(services);
        using var unit = new MySqlUnitOfWork(dbContext, eventTransactions: new MySqlCapEventTransactionFactory(publisher));

        Assert.Throws<InvalidOperationException>(() => unit.BeginTransaction(distributed: true));

        Assert.Null(dbContext.Database.CurrentTransaction);
        Assert.Null(publisher.Transaction);
        Assert.True(dbContext.Database.AutoSavepointsEnabled);
        unit.BeginTransaction();
        unit.Rollback();
    }

    [MySqlIntegrationFact]
    public void Cap_factory_does_not_dispose_an_existing_external_transaction()
    {
        using var dbContext = database.CreateDbContext();
        using var external = dbContext.Database.BeginTransaction();
        using var services = new ServiceCollection().BuildServiceProvider();
        var factory = new MySqlCapEventTransactionFactory(new TestCapPublisher(services));

        Assert.Throws<InvalidOperationException>(() => factory.BeginTransaction(dbContext, IsolationLevel.ReadCommitted));
        Assert.Same(external, dbContext.Database.CurrentTransaction);
        external.Rollback();
    }

    [MySqlIntegrationFact]
    public async Task MySql_provider_creates_table_and_persists_entities()
    {
        await database.ClearRecordsAsync();
        using var dbContext = database.CreateDbContext();
        var entity = new MySqlIntegrationEntity
        {
            Id = Random.Shared.NextInt64(1, long.MaxValue),
            Name = "provider-integration"
        };

        dbContext.Set<MySqlIntegrationEntity>().Add(entity);
        await dbContext.SaveChangesAsync();

        var persisted = await dbContext.Set<MySqlIntegrationEntity>().SingleAsync(x => x.Id == entity.Id);

        Assert.Equal(entity.Name, persisted.Name);
    }

    [MySqlIntegrationFact]
    public async Task MySql_unit_of_work_commits_and_rolls_back_real_transactions()
    {
        await database.ClearRecordsAsync();
        var rollbackId = Random.Shared.NextInt64(1, long.MaxValue);

        await using (var dbContext = database.CreateDbContext())
        {
            using var unitOfWork = new MySqlUnitOfWork(dbContext, NullLogger<MySqlUnitOfWork>.Instance);
            unitOfWork.BeginTransaction();
            dbContext.Set<MySqlIntegrationEntity>().Add(new MySqlIntegrationEntity { Id = rollbackId, Name = "rollback" });
            await dbContext.SaveChangesAsync();
            await unitOfWork.RollbackAsync();
        }

        await using (var dbContext = database.CreateDbContext())
        {
            Assert.False(await dbContext.Set<MySqlIntegrationEntity>().AnyAsync(x => x.Id == rollbackId));
        }

        var committedId = Random.Shared.NextInt64(1, long.MaxValue);
        await using (var dbContext = database.CreateDbContext())
        {
            using var unitOfWork = new MySqlUnitOfWork(dbContext, NullLogger<MySqlUnitOfWork>.Instance);
            unitOfWork.BeginTransaction();
            dbContext.Set<MySqlIntegrationEntity>().Add(new MySqlIntegrationEntity { Id = committedId, Name = "commit" });
            await dbContext.SaveChangesAsync();
            unitOfWork.Commit();
        }

        await using (var dbContext = database.CreateDbContext())
        {
            Assert.True(await dbContext.Set<MySqlIntegrationEntity>().AnyAsync(x => x.Id == committedId));
        }
    }

    [MySqlIntegrationFact]
    public async Task MySql_unit_of_work_commits_asynchronously_and_rolls_back_synchronously()
    {
        await database.ClearRecordsAsync();
        var rollbackId = Random.Shared.NextInt64(1, long.MaxValue);

        await using (var dbContext = database.CreateDbContext())
        {
            using var unitOfWork = new MySqlUnitOfWork(dbContext, NullLogger<MySqlUnitOfWork>.Instance);
            unitOfWork.BeginTransaction();
            dbContext.Set<MySqlIntegrationEntity>().Add(new MySqlIntegrationEntity { Id = rollbackId, Name = "sync-rollback" });
            await dbContext.SaveChangesAsync();
            unitOfWork.Rollback();
        }

        await using (var dbContext = database.CreateDbContext())
        {
            Assert.False(await dbContext.Set<MySqlIntegrationEntity>().AnyAsync(x => x.Id == rollbackId));
        }

        var committedId = Random.Shared.NextInt64(1, long.MaxValue);
        await using (var dbContext = database.CreateDbContext())
        {
            using var unitOfWork = new MySqlUnitOfWork(dbContext, NullLogger<MySqlUnitOfWork>.Instance);
            unitOfWork.BeginTransaction();
            dbContext.Set<MySqlIntegrationEntity>().Add(new MySqlIntegrationEntity { Id = committedId, Name = "async-commit" });
            await dbContext.SaveChangesAsync();
            await unitOfWork.CommitAsync();
        }

        await using (var dbContext = database.CreateDbContext())
        {
            Assert.True(await dbContext.Set<MySqlIntegrationEntity>().AnyAsync(x => x.Id == committedId));
        }
    }

    [MySqlIntegrationFact]
    public void MySql_unit_of_work_applies_isolation_level_and_rejects_nested_transactions()
    {
        using var dbContext = database.CreateDbContext();
        using var unitOfWork = new MySqlUnitOfWork(dbContext, NullLogger<MySqlUnitOfWork>.Instance);

        unitOfWork.BeginTransaction(IsolationLevel.Serializable);

        Assert.Equal(IsolationLevel.Serializable, dbContext.Database.CurrentTransaction!.GetDbTransaction().IsolationLevel);
        Assert.Throws<InvalidDataException>(() => unitOfWork.BeginTransaction());

        unitOfWork.Rollback();
    }

    [MySqlIntegrationFact]
    public async Task MySql_unit_of_work_enlists_cap_transaction_and_rolls_back_database_changes()
    {
        await database.ClearRecordsAsync();
        var id = Random.Shared.NextInt64(1, long.MaxValue);
        var services = new ServiceCollection();
        services.AddSingleton<IDispatcher, TestCapDispatcher>();
        using var serviceProvider = services.BuildServiceProvider();
        var publisher = new TestCapPublisher(serviceProvider);

        await using (var dbContext = database.CreateDbContext())
        {
            using var unitOfWork = new MySqlUnitOfWork(dbContext, NullLogger<MySqlUnitOfWork>.Instance, new MySqlCapEventTransactionFactory(publisher));
            unitOfWork.BeginTransaction(IsolationLevel.Serializable, distributed: true);

            Assert.NotNull(publisher.Transaction);
            Assert.False(publisher.Transaction.AutoCommit);
            var currentTransaction = dbContext.Database.CurrentTransaction!;
            Assert.Equal(IsolationLevel.Serializable, currentTransaction.GetDbTransaction().IsolationLevel);
            var capTransaction = Assert.IsAssignableFrom<IDbContextTransaction>(publisher.Transaction.DbTransaction);
            Assert.Same(currentTransaction.GetDbTransaction(), capTransaction.GetDbTransaction());

            dbContext.Set<MySqlIntegrationEntity>().Add(new MySqlIntegrationEntity { Id = id, Name = "cap-rollback" });
            await dbContext.SaveChangesAsync();
            await unitOfWork.RollbackAsync();
        }

        await using var verificationContext = database.CreateDbContext();
        Assert.False(await verificationContext.Set<MySqlIntegrationEntity>().AnyAsync(x => x.Id == id));
    }

    [MySqlIntegrationFact]
    public async Task Modulith_mysql_registration_applies_and_reverts_migrations_from_configured_assembly()
    {
        const string probeTable = "adnc_mysql_migration_probe";
        var historyTable = $"adnc_mysql_test_history_{Guid.NewGuid():N}";
        var services = new ServiceCollection();
        services.AddSingleton(TestDefaults.CreateOperater());
        services.AddSingleton<IModelConfigurationContributor, TestModelConfigurationContributor>();
        services.AddModulithEFCoreMySqlDbContext(
            TestDefaults.MySqlIntegrationConnectionString!,
            typeof(MySqlIntegrationMigration).Assembly.GetName().Name!);
        services.ConfigureDbContext<AdncDbContext>(builder => builder.UseMySql(
            TestDefaults.MySqlIntegrationConnectionString!,
            ServerVersion.AutoDetect(TestDefaults.MySqlIntegrationConnectionString!),
            options => options.MigrationsHistoryTable(historyTable)));

        using var provider = services.BuildServiceProvider();
        using var dbContext = provider.GetRequiredService<AdncDbContext>();

        Assert.Equal("Microting.EntityFrameworkCore.MySql", dbContext.Database.ProviderName);
        Assert.Equal("mysqlintegrationentity", dbContext.Model.FindEntityType(typeof(MySqlIntegrationEntity))!.GetTableName());
        Assert.Contains(
            "202612110001_MySqlIntegrationMigration",
            dbContext.Database.GetMigrations());

        var migrator = dbContext.GetService<IMigrator>();
        await dbContext.Database.OpenConnectionAsync();
        await using var lockCommand = dbContext.Database.GetDbConnection().CreateCommand();
        lockCommand.CommandText = "SELECT GET_LOCK('adnc_mysql_migration_probe_test', 10)";
        Assert.Equal(1L, Convert.ToInt64(await lockCommand.ExecuteScalarAsync()));
        try
        {
            Assert.Equal(0, await GetTableCountAsync(dbContext, probeTable));
            Assert.Equal(0, await GetTableCountAsync(dbContext, historyTable));
            var originalHistory = await GetDefaultMigrationHistoryAsync(dbContext);

            try
            {
                await migrator.MigrateAsync();

                Assert.Contains(
                    "202612110001_MySqlIntegrationMigration",
                    await dbContext.Database.GetAppliedMigrationsAsync());
                Assert.Equal(1, await GetTableCountAsync(dbContext, probeTable));
                await migrator.MigrateAsync("0");
                Assert.Equal(0, await GetTableCountAsync(dbContext, probeTable));
                Assert.Empty(await dbContext.Database.GetAppliedMigrationsAsync());
            }
            finally
            {
                await DropTestTableAsync(dbContext, probeTable);
                await DropTestTableAsync(dbContext, historyTable);
            }

            Assert.Equal(0, await GetTableCountAsync(dbContext, probeTable));
            Assert.Equal(0, await GetTableCountAsync(dbContext, historyTable));
            Assert.Equal(originalHistory, await GetDefaultMigrationHistoryAsync(dbContext));
        }
        finally
        {
            lockCommand.CommandText = "SELECT RELEASE_LOCK('adnc_mysql_migration_probe_test')";
            await lockCommand.ExecuteScalarAsync();
            await dbContext.Database.CloseConnectionAsync();
        }
    }

    private static async Task<long> GetTableCountAsync(AdncDbContext dbContext, string tableName)
    {
        await using var command = dbContext.Database.GetDbConnection().CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = DATABASE() AND table_name = @tableName";
        var parameter = command.CreateParameter();
        parameter.ParameterName = "@tableName";
        parameter.Value = tableName;
        command.Parameters.Add(parameter);
        return Convert.ToInt64(await command.ExecuteScalarAsync());
    }

    private static async Task DropTestTableAsync(AdncDbContext dbContext, string tableName)
    {
        await using var command = dbContext.Database.GetDbConnection().CreateCommand();
        command.CommandText = $"DROP TABLE IF EXISTS `{tableName}`";
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<string[]?> GetDefaultMigrationHistoryAsync(AdncDbContext dbContext)
    {
        if (await GetTableCountAsync(dbContext, "__EFMigrationsHistory") == 0)
        {
            return null;
        }

        await using var command = dbContext.Database.GetDbConnection().CreateCommand();
        command.CommandText = "SELECT MigrationId, ProductVersion FROM `__EFMigrationsHistory` ORDER BY MigrationId";
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<string>();
        while (await reader.ReadAsync())
        {
            rows.Add($"{reader.GetString(0)}\0{reader.GetString(1)}");
        }

        return [.. rows];
    }
}

internal sealed class TestCapPublisher(IServiceProvider serviceProvider) : ICapPublisher
{
    public AsyncLocal<ICapTransaction> TransactionContext { get; } = new();

    public IServiceProvider ServiceProvider { get; } = serviceProvider;

    public ICapTransaction? Transaction
    {
        get => TransactionContext.Value;
        set => TransactionContext.Value = value!;
    }

    public void Publish<T>(string name, T? contentObj, string? callbackName = null)
    {
    }

    public void Publish<T>(string name, T? contentObj, IDictionary<string, string?> headers)
    {
    }

    public Task PublishAsync<T>(string name, T? contentObj, string? callbackName = null, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task PublishAsync<T>(string name, T? contentObj, IDictionary<string, string?> headers, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public void PublishDelay<T>(TimeSpan delayTime, string name, T? contentObj, IDictionary<string, string?> headers)
    {
    }

    public void PublishDelay<T>(TimeSpan delayTime, string name, T? contentObj, string? callbackName = null)
    {
    }

    public Task PublishDelayAsync<T>(TimeSpan delayTime, string name, T? contentObj, IDictionary<string, string?> headers, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task PublishDelayAsync<T>(TimeSpan delayTime, string name, T? contentObj, string? callbackName = null, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}

internal sealed class TestCapDispatcher : IDispatcher
{
    public ValueTask StartAsync(CancellationToken stoppingToken) => ValueTask.CompletedTask;

    public void Dispose()
    {
    }

    public ValueTask EnqueueToPublish(MediumMessage message) => ValueTask.CompletedTask;

    public ValueTask EnqueueToExecute(MediumMessage message, ConsumerExecutorDescriptor? descriptor = null) => ValueTask.CompletedTask;

    public Task EnqueueToScheduler(MediumMessage message, DateTime publishTime, object? transaction = null) => Task.CompletedTask;
}

[DbContext(typeof(AdncDbContext))]
[Migration("202612110001_MySqlIntegrationMigration")]
public sealed class MySqlIntegrationMigration : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "adnc_mysql_migration_probe",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_adnc_mysql_migration_probe", x => x.Id));
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "adnc_mysql_migration_probe");
    }

    protected override void BuildTargetModel(ModelBuilder modelBuilder)
    {
    }
}
