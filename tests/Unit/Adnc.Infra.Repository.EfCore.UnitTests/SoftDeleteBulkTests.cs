using Adnc.Infra.Repository.EfCore;
using Adnc.Infra.Repository.TestSupport;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Adnc.Infra.Repository.EfCore.UnitTests;

public sealed class SoftDeleteBulkTests
{
    [Theory]
    [InlineData("delete")]
    [InlineData("update")]
    [InlineData("plain")]
    [InlineData("rollback")]
    [InlineData("update-flag")]
    [InlineData("cancellation")]
    public async Task Bulk_soft_delete_scenarios_on_sqlite(string scenario)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<SoftDeleteBulkContext>().UseSqlite(connection).Options;
        await using var context = new SoftDeleteBulkContext(options);
        await context.Database.EnsureCreatedAsync();
        var operater = TestDefaults.CreateOperater();

        switch (scenario)
        {
            case "delete":
                await SoftDeleteBulkScenarios.AuditedDeleteAsync(context, operater);
                break;
            case "update":
                await SoftDeleteBulkScenarios.AuditedUpdateAsync(context, operater);
                break;
            case "plain":
                await SoftDeleteBulkScenarios.PlainUpdateAndDeleteAsync(context, operater);
                break;
            case "rollback":
                await SoftDeleteBulkScenarios.RollbackAsync(context, operater);
                break;
            case "update-flag":
                await SoftDeleteBulkScenarios.UpdateSoftDeleteFlagAsync(context, operater);
                break;
            case "cancellation":
                await SoftDeleteBulkScenarios.CancellationAsync(context, operater);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(scenario));
        }
    }

    private sealed class SoftDeleteBulkContext(DbContextOptions<SoftDeleteBulkContext> options)
        : AdncDbContext(options, new NullModelConfigurationContributor(), TestDefaults.CreateOperater())
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) => SoftDeleteBulkScenarios.Configure(modelBuilder);
    }
}
