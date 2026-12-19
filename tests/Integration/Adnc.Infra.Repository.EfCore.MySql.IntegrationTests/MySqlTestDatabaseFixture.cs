using System.Data.Common;
using Adnc.Infra.Repository.EfCore;
using Adnc.Infra.Repository.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace Adnc.Infra.Repository.EfCore.MySql.IntegrationTests;

public sealed class MySqlTestDatabaseFixture : IAsyncLifetime
{
    private const string TableName = "adnc_mysql_repository_test_entities";

    private string _connectionString = string.Empty;
    private ServerVersion? _serverVersion;
    private AdncDbContext? _context;
    private bool _tableReady;

    public Task InitializeAsync()
    {
        _connectionString = TestDefaults.MySqlIntegrationConnectionString
            ?? throw new InvalidOperationException($"Set {TestDefaults.MySqlIntegrationConnectionStringEnvironmentVariable} to run MySQL integration tests.");

        EnsureDedicatedDatabase(_connectionString);
        _serverVersion = ServerVersion.AutoDetect(_connectionString);
        _context = CreateDbContext();

        return InitializeDatabaseAsync();
    }

    public async Task DisposeAsync()
    {
        if (_context is null)
        {
            return;
        }

        if (_tableReady)
        {
            await ClearRecordsAsync();
        }

        await _context.DisposeAsync();
        _context = null;
    }

    public MySqlIntegrationDbContext CreateDbContext()
    {
        if (_serverVersion is null)
        {
            throw new InvalidOperationException("The MySQL test database fixture has not been initialized.");
        }

        var options = new DbContextOptionsBuilder()
            .UseMySql(_connectionString, _serverVersion)
            .Options;

        return new MySqlIntegrationDbContext(options);
    }

    public async Task ClearRecordsAsync()
    {
        if (_context is null)
        {
            throw new InvalidOperationException("The MySQL test database fixture has not been initialized.");
        }

        await _context.Set<MySqlIntegrationEntity>().ExecuteDeleteAsync();
        await _context.Set<BulkAuditedSoftEntity>().IgnoreQueryFilters().ExecuteDeleteAsync();
        await _context.Set<BulkSoftEntity>().IgnoreQueryFilters().ExecuteDeleteAsync();
    }

    private async Task InitializeDatabaseAsync()
    {
        if (_context is null)
        {
            throw new InvalidOperationException("The MySQL test database context was not created.");
        }

        await _context.Database.OpenConnectionAsync();

        var existingTableCount = await ExecuteScalarAsync(
            $"SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = DATABASE() AND table_name = '{TableName}'");
        var totalTableCount = await ExecuteScalarAsync(
            "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = DATABASE()");

        if (existingTableCount == 0 && totalTableCount != 0)
        {
            throw new InvalidOperationException(
                $"The dedicated MySQL test database must be empty or already contain the test table '{TableName}'.");
        }

        if (existingTableCount == 0)
        {
            await _context.Database.EnsureCreatedAsync();
        }

        await _context.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS adnc_bulk_audited_soft_test_entities (
                Id bigint NOT NULL PRIMARY KEY,
                Name varchar(100) NOT NULL,
                IsDeleted tinyint(1) NOT NULL DEFAULT 0,
                CreateBy bigint NOT NULL,
                CreateTime datetime(6) NOT NULL,
                ModifyBy bigint NOT NULL,
                ModifyTime datetime(6) NOT NULL
            )
            """);
        await _context.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS adnc_bulk_soft_test_entities (
                Id bigint NOT NULL PRIMARY KEY,
                Name varchar(100) NOT NULL,
                IsDeleted tinyint(1) NOT NULL DEFAULT 0
            )
            """);

        _tableReady = true;
        await ClearRecordsAsync();
    }

    private async Task<long> ExecuteScalarAsync(string commandText)
    {
        if (_context is null)
        {
            throw new InvalidOperationException("The MySQL test database context was not created.");
        }

        await using var command = _context.Database.GetDbConnection().CreateCommand();
        command.CommandText = commandText;
        var result = await command.ExecuteScalarAsync();
        return Convert.ToInt64(result);
    }

    internal static void EnsureDedicatedDatabase(string connectionString)
    {
        var builder = new DbConnectionStringBuilder { ConnectionString = connectionString };
        var database = builder.Keys
            .Cast<string>()
            .Where(key => string.Equals(key, "Database", StringComparison.OrdinalIgnoreCase))
            .Select(key => Convert.ToString(builder[key]))
            .SingleOrDefault();

        if (!string.Equals(database, TestDefaults.MySqlIntegrationDatabaseName, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"MySQL integration tests are restricted to the '{TestDefaults.MySqlIntegrationDatabaseName}' database.");
        }
    }
}

public sealed class MySqlIntegrationDbContext(DbContextOptions options)
    : AdncDbContext(options, new NullModelConfigurationContributor(), TestDefaults.CreateOperater())
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<MySqlIntegrationEntity>(entity =>
        {
            entity.ToTable("adnc_mysql_repository_test_entities");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
        });
        SoftDeleteBulkScenarios.Configure(modelBuilder);
    }
}

public sealed class MySqlIntegrationEntity : Entity
{
    public string Name { get; set; } = string.Empty;
}

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class MySqlIntegrationCollection : ICollectionFixture<MySqlTestDatabaseFixture>
{
    public const string Name = "MySQL integration tests";
}
