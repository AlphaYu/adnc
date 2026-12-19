using Adnc.Infra.Repository.Dapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Adnc.Infra.Repository.EfCore.UnitTests;

public class EfRepositoryTests
{
    [Fact]
    public void AdoQuerier_without_dependency_throws_argument_null_exception()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        var sut = RepositorySqliteTestSupport.CreateEfRepository<RepoEntity>(scope.Context);

        var ex = Assert.Throws<ArgumentNullException>(() => _ = sut.AdoQuerier);

        Assert.Equal("_adoQuerier", ex.ParamName);
    }

    [Fact]
    public async Task AdoQuerier_with_no_connection_reuses_current_db_context_connection()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        var adoQuerier = new DapperRepository();
        var sut = RepositorySqliteTestSupport.CreateEfRepository<RepoEntity>(scope.Context, adoQuerier);

        var value = await sut.AdoQuerier.QuerySingleAsync<long>("select 1;");

        Assert.Equal(1, value);
        Assert.True(adoQuerier.HasDbConnection());
    }

    [Fact]
    public async Task AdoQuerier_with_existing_connection_is_not_overwritten()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        using var externalConnection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
        externalConnection.Open();
        await using (var command = externalConnection.CreateCommand())
        {
            command.CommandText = "create table Marker (Value integer not null); insert into Marker (Value) values (42);";
            await command.ExecuteNonQueryAsync();
        }

        var adoQuerier = new DapperRepository();
        adoQuerier.ChangeOrSetDbConnection(externalConnection);

        var sut = RepositorySqliteTestSupport.CreateEfRepository<RepoEntity>(scope.Context, adoQuerier);

        var value = await sut.AdoQuerier.QuerySingleAsync<long>("select Value from Marker limit 1;");

        Assert.Equal(42, value);
    }

    [Fact]
    public async Task ExecuteSqlRawAsync_executes_sql_against_entity_table()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        RepositorySqliteTestSupport.SeedRepoEntities(scope.Context);
        var sut = RepositorySqliteTestSupport.CreateEfRepository<RepoEntity>(scope.Context);

        var rows = await sut.ExecuteSqlRawAsync("update RepoEntities set Name = 'raw-updated' where Id = 1;");

        Assert.Equal(1, rows);
        Assert.Equal("raw-updated", await scope.Context.RepoEntities.Where(x => x.Id == 1).Select(x => x.Name).SingleAsync());
    }

    [Fact]
    public async Task ExecuteSqlInterpolatedAsync_executes_parameterized_sql_against_entity_table()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        RepositorySqliteTestSupport.SeedRepoEntities(scope.Context);
        var sut = RepositorySqliteTestSupport.CreateEfRepository<RepoEntity>(scope.Context);

        var rows = await sut.ExecuteSqlInterpolatedAsync($"update RepoEntities set Name = {"interpolated-updated"} where Id = {2};");

        Assert.Equal(1, rows);
        Assert.Equal("interpolated-updated", await scope.Context.RepoEntities.Where(x => x.Id == 2).Select(x => x.Name).SingleAsync());
    }

    [Fact]
    public async Task CurrentDbTransaction_returns_underlying_relational_transaction()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        var sut = RepositorySqliteTestSupport.CreateEfRepository<RepoEntity>(scope.Context);

        await using var transaction = await scope.Context.Database.BeginTransactionAsync();

        Assert.Same(transaction.GetDbTransaction(), sut.CurrentDbTransaction);
    }

    [Fact]
    public void GetQueryable_returns_entities_of_current_repository_type()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        RepositorySqliteTestSupport.SeedRepoEntities(scope.Context);
        scope.Context.ChangeTracker.Clear();
        var sut = RepositorySqliteTestSupport.CreateEfRepository<RepoEntity>(scope.Context);

        var entities = sut.GetQueryable().ToList();

        Assert.Equal(3, entities.Count);
        Assert.Empty(scope.Context.ChangeTracker.Entries<RepoEntity>());
    }

    [Fact]
    public void GetQueryable_of_third_entity_type_returns_requested_set()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        RepositorySqliteTestSupport.SeedOtherEntities(scope.Context);
        scope.Context.ChangeTracker.Clear();
        var sut = RepositorySqliteTestSupport.CreateEfRepository<RepoEntity>(scope.Context);

        var entities = sut.GetQueryable<OtherRepoEntity>().ToList();

        Assert.Equal(2, entities.Count);
        Assert.All(entities, entity => Assert.StartsWith("other-", entity.Name));
    }

    [Fact]
    public async Task FetchAsync_without_order_expression_returns_a_matching_entity()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        RepositorySqliteTestSupport.SeedRepoEntities(scope.Context);
        scope.Context.ChangeTracker.Clear();
        var sut = RepositorySqliteTestSupport.CreateEfRepository<RepoEntity>(scope.Context);

        var result = await sut.FetchAsync(x => x.Score >= 10);

        Assert.NotNull(result);
        Assert.Contains(result!.Id, new long[] { 1, 2, 3 });
    }

    [Fact]
    public async Task FetchAsync_with_navigation_property_includes_related_entity()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        RepositorySqliteTestSupport.SeedRepoEntities(scope.Context);
        scope.Context.ChangeTracker.Clear();
        var sut = RepositorySqliteTestSupport.CreateEfRepository<RepoEntity>(scope.Context);

        var result = await sut.FetchAsync(x => x.Id == 1, x => x.Category!, writeDb: true, noTracking: false);

        Assert.NotNull(result);
        Assert.NotNull(result!.Category);
        Assert.Equal("cat-a", result.Category!.Name);
        Assert.NotEmpty(scope.Context.ChangeTracker.Entries<RepoEntity>());
    }

    [Fact]
    public async Task FetchAsync_selector_with_custom_order_returns_projected_value()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        RepositorySqliteTestSupport.SeedRepoEntities(scope.Context);
        scope.Context.ChangeTracker.Clear();
        var sut = RepositorySqliteTestSupport.CreateEfRepository<RepoEntity>(scope.Context);

        var result = await sut.FetchAsync(x => x.Name, x => x.Score >= 10, x => x.Score, ascending: true);

        Assert.Equal("entity-1", result);
    }

    [Fact]
    public async Task DeleteAsync_removes_tracked_entity_from_database()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        RepositorySqliteTestSupport.SeedRepoEntities(scope.Context);
        _ = await scope.Context.RepoEntities.SingleAsync(x => x.Id == 1);
        var sut = RepositorySqliteTestSupport.CreateEfRepository<RepoEntity>(scope.Context);

#pragma warning disable CS0618
        var rows = await sut.DeleteAsync(1);
#pragma warning restore CS0618

        Assert.Equal(1, rows);
        Assert.False(await scope.Context.RepoEntities.AnyAsync(x => x.Id == 1));
    }

    [Fact]
    public async Task DeleteAsync_removes_untracked_existing_entity_from_database()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        RepositorySqliteTestSupport.SeedRepoEntities(scope.Context);
        scope.Context.ChangeTracker.Clear();
        var sut = RepositorySqliteTestSupport.CreateEfRepository<RepoEntity>(scope.Context);

#pragma warning disable CS0618
        var rows = await sut.DeleteAsync(2);
#pragma warning restore CS0618

        Assert.Equal(1, rows);
        Assert.False(await scope.Context.RepoEntities.AnyAsync(x => x.Id == 2));
    }

    [Fact]
    public async Task DeleteAsync_returns_zero_when_no_entity_matches()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        var sut = RepositorySqliteTestSupport.CreateEfRepository<RepoEntity>(scope.Context);

#pragma warning disable CS0618
        var rows = await sut.DeleteAsync(999);
#pragma warning restore CS0618

        Assert.Equal(0, rows);
    }

    [Fact]
    public async Task ExecuteDeleteAsync_physically_deletes_non_soft_delete_entities()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        scope.Context.RepoEntities.AddRange(
            new RepoEntity { Id = 1, Name = "entity-1", Score = 10 },
            new RepoEntity { Id = 2, Name = "entity-2", Score = 20 });
        scope.Context.SaveChanges();
        var sut = RepositorySqliteTestSupport.CreateEfRepository<RepoEntity>(scope.Context);

        var rows = await sut.ExecuteDeleteAsync(x => x.Score >= 20);

        Assert.Equal(1, rows);
        Assert.Equal([1L], await scope.Context.RepoEntities.OrderBy(x => x.Id).Select(x => x.Id).ToListAsync());
    }

    [Fact]
    public async Task ExecuteDeleteAsync_soft_delete_entities_marks_is_deleted()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        scope.Context.SoftDeleteRepoEntities.AddRange(
            new SoftDeleteRepoEntity { Id = 1, Name = "soft-1" },
            new SoftDeleteRepoEntity { Id = 2, Name = "soft-2" });
        scope.Context.SaveChanges();
        var sut = RepositorySqliteTestSupport.CreateEfRepository<SoftDeleteRepoEntity>(scope.Context);

        var rows = await sut.ExecuteDeleteAsync(x => x.Id == 2);

        Assert.Equal(1, rows);
        Assert.False(await scope.Context.SoftDeleteRepoEntities.Where(x => x.Id == 1).Select(x => x.IsDeleted).SingleAsync());
        Assert.True(await scope.Context.SoftDeleteRepoEntities.Where(x => x.Id == 2).Select(x => x.IsDeleted).SingleAsync());
    }

    [Fact]
    public async Task ExecuteDeleteAsync_full_audit_soft_delete_updates_audit_fields()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        scope.Context.AuditedSoftDeleteRepoEntities.AddRange(
            new AuditedSoftDeleteRepoEntity { Id = 1, Name = "audited-soft-1", CreateBy = 1, CreateTime = DateTime.UnixEpoch },
            new AuditedSoftDeleteRepoEntity { Id = 2, Name = "audited-soft-2", CreateBy = 1, CreateTime = DateTime.UnixEpoch });
        scope.Context.SaveChanges();
        var sut = RepositorySqliteTestSupport.CreateEfRepository<AuditedSoftDeleteRepoEntity>(scope.Context);
        var before = DateTime.Now.AddSeconds(-1);

        var rows = await sut.ExecuteDeleteAsync(x => x.Id == 2);

        scope.Context.ChangeTracker.Clear();
        var after = DateTime.Now.AddSeconds(1);
        var entity = await scope.Context.AuditedSoftDeleteRepoEntities.SingleAsync(x => x.Id == 2);
        Assert.Equal(1, rows);
        Assert.True(entity.IsDeleted);
        Assert.Equal(99, entity.ModifyBy);
        Assert.InRange(entity.ModifyTime, before, after);
    }

    [Fact]
    public async Task UpdateRangeAsync_saves_different_values_on_tracked_entities()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        scope.Context.RepoEntities.AddRange(
            new RepoEntity { Id = 1, Name = "entity-1", Score = 10 },
            new RepoEntity { Id = 2, Name = "entity-2", Score = 20 });
        await scope.Context.SaveChangesAsync();
        scope.Context.ChangeTracker.Clear();
        var entities = await scope.Context.RepoEntities.OrderBy(x => x.Id).ToListAsync();
        entities[0].Name = "updated-1";
        entities[1].Name = "updated-2";
        entities[1].Score = 200;
        var repository = RepositorySqliteTestSupport.CreateEfRepository<RepoEntity>(scope.Context);

        Assert.Equal(2, await repository.UpdateRangeAsync(entities));
        scope.Context.ChangeTracker.Clear();
        var saved = await scope.Context.RepoEntities.OrderBy(x => x.Id).ToListAsync();
        Assert.Equal(("updated-1", 10), (saved[0].Name, saved[0].Score));
        Assert.Equal(("updated-2", 200), (saved[1].Name, saved[1].Score));
    }

    [Fact]
    public async Task ExecuteUpdateAsync_updates_only_requested_fields_for_non_audited_entities()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        scope.Context.RepoEntities.AddRange(
            new RepoEntity { Id = 1, Name = "entity-1", Score = 10 },
            new RepoEntity { Id = 2, Name = "entity-2", Score = 20 });
        scope.Context.SaveChanges();
        var sut = RepositorySqliteTestSupport.CreateEfRepository<RepoEntity>(scope.Context);

        var rows = await sut.ExecuteUpdateAsync(x => x.Score >= 20, setters => setters.SetProperty(entity => entity.Name, "bulk-updated"));

        Assert.Equal(1, rows);
        Assert.Equal("entity-1", await scope.Context.RepoEntities.Where(x => x.Id == 1).Select(x => x.Name).SingleAsync());
        Assert.Equal("bulk-updated", await scope.Context.RepoEntities.Where(x => x.Id == 2).Select(x => x.Name).SingleAsync());
    }

    [Fact]
    public async Task ExecuteUpdateAsync_full_audit_entities_append_modify_fields()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        scope.Context.AuditedRepoEntities.AddRange(
            new AuditedRepoEntity { Id = 1, Name = "audited-1", Score = 10, CreateBy = 1, CreateTime = DateTime.UnixEpoch },
            new AuditedRepoEntity { Id = 2, Name = "audited-2", Score = 20, CreateBy = 1, CreateTime = DateTime.UnixEpoch });
        scope.Context.SaveChanges();
        var sut = RepositorySqliteTestSupport.CreateEfRepository<AuditedRepoEntity>(scope.Context);
        var before = DateTime.Now.AddSeconds(-1);

        var rows = await sut.ExecuteUpdateAsync(x => x.Id == 2, setters => setters.SetProperty(entity => entity.Name, "audit-updated"));

        scope.Context.ChangeTracker.Clear();
        var after = DateTime.Now.AddSeconds(1);
        var entity = await scope.Context.AuditedRepoEntities.SingleAsync(x => x.Id == 2);
        Assert.Equal(1, rows);
        Assert.Equal("audit-updated", entity.Name);
        Assert.Equal(99, entity.ModifyBy);
        Assert.InRange(entity.ModifyTime, before, after);
    }
}
