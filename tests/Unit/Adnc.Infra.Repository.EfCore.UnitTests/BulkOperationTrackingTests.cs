using Microsoft.EntityFrameworkCore;

namespace Adnc.Infra.Repository.EfCore.UnitTests;

public sealed class BulkOperationTrackingTests
{
    [Fact]
    public async Task Bulk_update_leaves_tracked_values_stale_and_later_save_can_overwrite_it()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        var entity = new RepoEntity { Id = 1, Name = "initial", Score = 10 };
        var other = new OtherRepoEntity { Id = 2, Name = "before" };
        scope.Context.AddRange(entity, other);
        await scope.Context.SaveChangesAsync();
        other.Name = "pending";
        var repository = RepositorySqliteTestSupport.CreateEfRepository<RepoEntity>(scope.Context);

        Assert.Equal(1, await repository.ExecuteUpdateAsync(x => x.Id == 1, setters => setters.SetProperty(x => x.Score, 20)));

        Assert.Equal(10, entity.Score);
        Assert.Equal(20, await scope.Context.RepoEntities.AsNoTracking().Where(x => x.Id == 1).Select(x => x.Score).SingleAsync());
        Assert.Equal("pending", other.Name);
        Assert.Equal("before", await scope.Context.OtherRepoEntities.AsNoTracking().Where(x => x.Id == 2).Select(x => x.Name).SingleAsync());

        entity.Score += 5;
        await scope.Context.SaveChangesAsync();
        Assert.Equal(15, await scope.Context.RepoEntities.AsNoTracking().Where(x => x.Id == 1).Select(x => x.Score).SingleAsync());
        Assert.Equal("pending", await scope.Context.OtherRepoEntities.AsNoTracking().Where(x => x.Id == 2).Select(x => x.Name).SingleAsync());
    }

    [Fact]
    public async Task Reload_after_bulk_update_refreshes_only_the_selected_entity()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        var entity = new RepoEntity { Id = 1, Name = "initial", Score = 10 };
        var other = new OtherRepoEntity { Id = 2, Name = "before" };
        scope.Context.AddRange(entity, other);
        await scope.Context.SaveChangesAsync();
        other.Name = "pending";
        var repository = RepositorySqliteTestSupport.CreateEfRepository<RepoEntity>(scope.Context);

        Assert.Equal(1, await repository.ExecuteUpdateAsync(x => x.Id == 1, setters => setters.SetProperty(x => x.Score, 20)));
        await scope.Context.Entry(entity).ReloadAsync();

        Assert.Equal(20, entity.Score);
        Assert.Equal("pending", other.Name);
        Assert.Equal(1, await scope.Context.SaveChangesAsync());
        Assert.Equal("pending", await scope.Context.OtherRepoEntities.AsNoTracking().Where(x => x.Id == 2).Select(x => x.Name).SingleAsync());
    }

    [Fact]
    public async Task Bulk_physical_delete_leaves_entity_tracked_and_subsequent_update_conflicts()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        var entity = new RepoEntity { Id = 1, Name = "initial" };
        scope.Context.Add(entity);
        await scope.Context.SaveChangesAsync();
        var repository = RepositorySqliteTestSupport.CreateEfRepository<RepoEntity>(scope.Context);

        Assert.Equal(1, await repository.ExecuteDeleteAsync(x => x.Id == 1));

        Assert.Equal(EntityState.Unchanged, scope.Context.Entry(entity).State);
        Assert.False(await scope.Context.RepoEntities.AsNoTracking().AnyAsync(x => x.Id == 1));
        entity.Name = "changed";
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => scope.Context.SaveChangesAsync());
    }

    [Fact]
    public async Task Bulk_soft_delete_leaves_tracked_entity_unchanged()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        var entity = new AuditedSoftDeleteRepoEntity { Id = 1, Name = "initial" };
        scope.Context.Add(entity);
        await scope.Context.SaveChangesAsync();
        var repository = RepositorySqliteTestSupport.CreateEfRepository<AuditedSoftDeleteRepoEntity>(scope.Context);

        Assert.Equal(1, await repository.ExecuteDeleteAsync(x => x.Id == 1));

        Assert.False(entity.IsDeleted);
        Assert.Equal(EntityState.Unchanged, scope.Context.Entry(entity).State);
        Assert.True(await scope.Context.AuditedSoftDeleteRepoEntities.AsNoTracking().Where(x => x.Id == 1).Select(x => x.IsDeleted).SingleAsync());
        await scope.Context.Entry(entity).ReloadAsync();
        Assert.True(entity.IsDeleted);
    }
}
