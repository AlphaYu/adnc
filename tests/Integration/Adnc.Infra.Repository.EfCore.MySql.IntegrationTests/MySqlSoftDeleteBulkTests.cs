using Adnc.Infra.Repository.TestSupport;

namespace Adnc.Infra.Repository.EfCore.MySql.IntegrationTests;

[Collection(MySqlIntegrationCollection.Name)]
public sealed class MySqlSoftDeleteBulkTests(MySqlTestDatabaseFixture database)
{
    [MySqlIntegrationFact]
    public async Task Bulk_soft_delete_updates_audited_rows_and_preserves_filters_and_tracking()
    {
        await database.ClearRecordsAsync();
        await using var context = database.CreateDbContext();
        await SoftDeleteBulkScenarios.AuditedDeleteAsync(context, TestDefaults.CreateOperater());
    }

    [MySqlIntegrationFact]
    public async Task Bulk_update_of_soft_delete_rows_preserves_filters_and_tracking()
    {
        await database.ClearRecordsAsync();
        await using var context = database.CreateDbContext();
        await SoftDeleteBulkScenarios.AuditedUpdateAsync(context, TestDefaults.CreateOperater());
    }

    [MySqlIntegrationFact]
    public async Task Bulk_operations_support_soft_delete_without_audit_fields()
    {
        await database.ClearRecordsAsync();
        await using var context = database.CreateDbContext();
        await SoftDeleteBulkScenarios.PlainUpdateAndDeleteAsync(context, TestDefaults.CreateOperater());
    }

    [MySqlIntegrationFact]
    public async Task Bulk_soft_delete_operations_roll_back_with_transaction()
    {
        await database.ClearRecordsAsync();
        await using var context = database.CreateDbContext();
        await SoftDeleteBulkScenarios.RollbackAsync(context, TestDefaults.CreateOperater());
    }

    [MySqlIntegrationFact]
    public async Task Bulk_update_can_set_soft_delete_flag_but_cannot_restore_filtered_rows()
    {
        await database.ClearRecordsAsync();
        await using var context = database.CreateDbContext();
        await SoftDeleteBulkScenarios.UpdateSoftDeleteFlagAsync(context, TestDefaults.CreateOperater());
    }

    [MySqlIntegrationFact]
    public async Task Cancelled_bulk_operations_do_not_modify_soft_delete_rows()
    {
        await database.ClearRecordsAsync();
        await using var context = database.CreateDbContext();
        await SoftDeleteBulkScenarios.CancellationAsync(context, TestDefaults.CreateOperater());
    }
}
