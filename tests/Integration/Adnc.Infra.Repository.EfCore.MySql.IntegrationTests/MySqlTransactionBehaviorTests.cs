using System.Data;
using Adnc.Infra.Repository.EfCore.MySql.Transaction;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Adnc.Infra.Repository;
using Adnc.Infra.Repository.EfCore;

namespace Adnc.Infra.Repository.EfCore.MySql.IntegrationTests;

[Collection(MySqlIntegrationCollection.Name)]
public sealed class MySqlTransactionBehaviorTests(MySqlTestDatabaseFixture database)
{
    [MySqlIntegrationFact]
    public async Task Same_unit_of_work_can_commit_then_roll_back_another_transaction()
    {
        await database.ClearRecordsAsync();
        var committedId = Random.Shared.NextInt64(1, long.MaxValue);
        var rolledBackId = Random.Shared.NextInt64(1, long.MaxValue);
        await using var context = database.CreateDbContext();
        using var unit = new MySqlUnitOfWork(context, NullLogger<MySqlUnitOfWork>.Instance);
        unit.BeginTransaction();
        context.Add(new MySqlIntegrationEntity { Id = committedId, Name = "committed" });
        await context.SaveChangesAsync();
        await unit.CommitAsync();
        Assert.Null(context.Database.CurrentTransaction);
        Assert.True(context.Database.AutoSavepointsEnabled);

        unit.BeginTransaction();
        context.Add(new MySqlIntegrationEntity { Id = rolledBackId, Name = "rolled-back" });
        await context.SaveChangesAsync();
        await unit.RollbackAsync();
        Assert.Null(context.Database.CurrentTransaction);
        Assert.True(context.Database.AutoSavepointsEnabled);

        await using var verify = database.CreateDbContext();
        Assert.True(await verify.Set<MySqlIntegrationEntity>().AnyAsync(x => x.Id == committedId));
        Assert.False(await verify.Set<MySqlIntegrationEntity>().AnyAsync(x => x.Id == rolledBackId));
    }

    [MySqlIntegrationFact]
    public async Task Registered_unit_of_work_commits_local_transaction_without_cap()
    {
        await database.ClearRecordsAsync();
        var id = Random.Shared.NextInt64(1, long.MaxValue);
        var services = new ServiceCollection();
        services.AddEfCoreMySqlModule(
            TestDefaults.MySqlIntegrationConnectionString!,
            typeof(MySqlUnitOfWork).Assembly,
            _ => { },
            _ => { });
        services.AddScoped<AdncDbContext>(_ => database.CreateDbContext());

        using (var provider = services.BuildServiceProvider())
        using (var scope = provider.CreateScope())
        {
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var context = scope.ServiceProvider.GetRequiredService<AdncDbContext>();
            unitOfWork.BeginTransaction();
            context.Add(new MySqlIntegrationEntity { Id = id, Name = "local-without-cap" });
            await context.SaveChangesAsync();
            await unitOfWork.CommitAsync();
        }

        await using var verify = database.CreateDbContext();
        Assert.True(await verify.Set<MySqlIntegrationEntity>().AnyAsync(x => x.Id == id));
    }

    [MySqlIntegrationFact]
    public async Task Database_error_can_be_recovered_within_a_local_transaction()
    {
        await database.ClearRecordsAsync();
        var id = Random.Shared.NextInt64(1, long.MaxValue);
        var recoveredId = Random.Shared.NextInt64(1, long.MaxValue);
        await using (var context = database.CreateDbContext())
        {
            using var unitOfWork = new MySqlUnitOfWork(context, NullLogger<MySqlUnitOfWork>.Instance);
            unitOfWork.BeginTransaction();
            context.Add(new MySqlIntegrationEntity { Id = id, Name = "first" });
            await context.SaveChangesAsync();
            context.ChangeTracker.Clear();

            context.Add(new MySqlIntegrationEntity { Id = id, Name = "duplicate" });
            await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
            context.ChangeTracker.Clear();
            context.Add(new MySqlIntegrationEntity { Id = recoveredId, Name = "recovered" });
            await context.SaveChangesAsync();
            await unitOfWork.CommitAsync();
        }

        await using var verify = database.CreateDbContext();
        Assert.True(await verify.Set<MySqlIntegrationEntity>().AnyAsync(x => x.Id == id));
        Assert.True(await verify.Set<MySqlIntegrationEntity>().AnyAsync(x => x.Id == recoveredId));
    }

    [MySqlIntegrationFact]
    public async Task Disposing_uncommitted_unit_of_work_rolls_back_and_allows_new_transaction()
    {
        await database.ClearRecordsAsync();
        var rolledBackId = Random.Shared.NextInt64(1, long.MaxValue);
        var committedId = Random.Shared.NextInt64(1, long.MaxValue);
        await using (var context = database.CreateDbContext())
        {
            using (var unitOfWork = new MySqlUnitOfWork(context, NullLogger<MySqlUnitOfWork>.Instance))
            {
                unitOfWork.BeginTransaction();
                context.Add(new MySqlIntegrationEntity { Id = rolledBackId, Name = "uncommitted" });
                await context.SaveChangesAsync();
            }

            Assert.Null(context.Database.CurrentTransaction);
            context.ChangeTracker.Clear();
            using var nextUnitOfWork = new MySqlUnitOfWork(context, NullLogger<MySqlUnitOfWork>.Instance);
            nextUnitOfWork.BeginTransaction();
            context.Add(new MySqlIntegrationEntity { Id = committedId, Name = "committed" });
            await context.SaveChangesAsync();
            await nextUnitOfWork.CommitAsync();
        }

        await using var verify = database.CreateDbContext();
        Assert.False(await verify.Set<MySqlIntegrationEntity>().AnyAsync(x => x.Id == rolledBackId));
        Assert.True(await verify.Set<MySqlIntegrationEntity>().AnyAsync(x => x.Id == committedId));
    }

    [MySqlIntegrationFact]
    public async Task Read_committed_hides_uncommitted_writes_and_sees_them_after_commit()
    {
        await database.ClearRecordsAsync();
        var id = Random.Shared.NextInt64(1, long.MaxValue);
        await using var writer = database.CreateDbContext();
        await using var reader = database.CreateDbContext();
        using var writerUnitOfWork = new MySqlUnitOfWork(writer, NullLogger<MySqlUnitOfWork>.Instance);
        using var readerUnitOfWork = new MySqlUnitOfWork(reader, NullLogger<MySqlUnitOfWork>.Instance);
        writerUnitOfWork.BeginTransaction(IsolationLevel.ReadCommitted);
        readerUnitOfWork.BeginTransaction(IsolationLevel.ReadCommitted);

        writer.Add(new MySqlIntegrationEntity { Id = id, Name = "visibility" });
        await writer.SaveChangesAsync();

        Assert.False(await reader.Set<MySqlIntegrationEntity>().AsNoTracking().AnyAsync(x => x.Id == id));
        await writerUnitOfWork.CommitAsync();
        Assert.True(await reader.Set<MySqlIntegrationEntity>().AsNoTracking().AnyAsync(x => x.Id == id));
        await readerUnitOfWork.RollbackAsync();
    }
}
