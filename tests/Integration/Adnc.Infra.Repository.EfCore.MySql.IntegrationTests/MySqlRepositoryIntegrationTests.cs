using Adnc.Infra.Repository;
using Adnc.Infra.Repository.EfCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Adnc.Infra.Repository.EfCore.MySql.IntegrationTests;

[Collection(MySqlIntegrationCollection.Name)]
public sealed class MySqlRepositoryIntegrationTests(MySqlTestDatabaseFixture database)
{
    [MySqlIntegrationFact]
    public async Task Registered_repository_inserts_queries_updates_and_deletes_on_mysql()
    {
        await database.ClearRecordsAsync();
        var services = new ServiceCollection();
        services.AddSingleton(TestDefaults.CreateOperater());
        services.AddEfCoreMySqlModule(
            TestDefaults.MySqlIntegrationConnectionString!,
            typeof(TestModelConfigurationContributor).Assembly,
            _ => { },
            _ => { });
        services.AddScoped<AdncDbContext>(_ => database.CreateDbContext());

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IEfRepository<MySqlIntegrationEntity>>();
        var firstId = Random.Shared.NextInt64(1, long.MaxValue);
        var secondId = Random.Shared.NextInt64(1, long.MaxValue);

        Assert.Equal(2, await repository.InsertRangeAsync([
            new MySqlIntegrationEntity { Id = firstId, Name = "initial-one" },
            new MySqlIntegrationEntity { Id = secondId, Name = "initial-two" }
        ]));
        Assert.Equal(2, await repository.CountAsync(x => x.Name.StartsWith("initial-")));
        Assert.Equal(2, await repository.ExecuteUpdateAsync(
            x => x.Name.StartsWith("initial-"),
            setters => setters.SetProperty(x => x.Name, x => x.Name.Replace("initial-", "updated-"))));
        Assert.Equal("updated-one", await repository.FetchAsync(x => x.Name, x => x.Id == firstId));
        var tracked = await repository.FetchAsync(x => x.Id == secondId, noTracking: false);
        Assert.NotNull(tracked);
        tracked.Name = "tracked-update";
        Assert.Equal(1, await repository.UpdateAsync(tracked));
        Assert.Equal("tracked-update", await repository.FetchAsync(x => x.Name, x => x.Id == secondId));
        Assert.Equal(1, await repository.ExecuteDeleteAsync(x => x.Id == firstId));
        Assert.False(await repository.AnyAsync(x => x.Id == firstId));
        Assert.True(await repository.AnyAsync(x => x.Id == secondId));
    }

    [MySqlIntegrationFact]
    public async Task Mysql_round_trips_unicode_and_enforces_column_length_in_strict_mode()
    {
        await database.ClearRecordsAsync();
        var validId = Random.Shared.NextInt64(1, long.MaxValue);
        var invalidId = Random.Shared.NextInt64(1, long.MaxValue);
        await using (var context = database.CreateDbContext())
        {
            await context.Database.OpenConnectionAsync();
            await context.Database.ExecuteSqlRawAsync("SET SESSION sql_mode = 'STRICT_ALL_TABLES'");
            context.Add(new MySqlIntegrationEntity { Id = validId, Name = "中文 café" });
            await context.SaveChangesAsync();
            context.Add(new MySqlIntegrationEntity { Id = invalidId, Name = new string('x', 101) });
            await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }

        await using var verify = database.CreateDbContext();
        Assert.Equal("中文 café", await verify.Set<MySqlIntegrationEntity>()
            .Where(x => x.Id == validId).Select(x => x.Name).SingleAsync());
        Assert.False(await verify.Set<MySqlIntegrationEntity>().AnyAsync(x => x.Id == invalidId));
    }
}
