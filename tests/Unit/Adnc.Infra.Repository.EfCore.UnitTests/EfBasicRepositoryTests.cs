using System.Linq.Expressions;
using Adnc.Infra.Repository.EfCore.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Adnc.Infra.Repository.EfCore.UnitTests;

public class EfBasicRepositoryTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Delete_soft_deletes_soft_deletable_entities_and_saves_other_changes(bool range)
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        var entity = new SoftDeleteRepoEntity { Id = 1, Name = "soft-deletable" };
        var other = new OtherRepoEntity { Id = 2, Name = "before" };
        scope.Context.AddRange(entity, other);
        await scope.Context.SaveChangesAsync();
        entity.Name = "changed-before-delete";
        other.Name = "changed";
        var repository = new EfBasicRepository<SoftDeleteRepoEntity>(scope.Context);

        var rows = range ? await repository.DeleteRangeAsync([entity]) : await repository.DeleteAsync(entity);

        Assert.Equal(2, rows);
        Assert.Equal(EntityState.Unchanged, scope.Context.Entry(entity).State);
        Assert.True(await scope.Context.SoftDeleteRepoEntities.IgnoreQueryFilters().AnyAsync(x => x.Id == 1 && x.IsDeleted));
        Assert.Equal("soft-deletable", await scope.Context.SoftDeleteRepoEntities.IgnoreQueryFilters().Where(x => x.Id == 1).Select(x => x.Name).SingleAsync());
        Assert.Equal("changed", await scope.Context.OtherRepoEntities.AsNoTracking().Where(x => x.Id == 2).Select(x => x.Name).SingleAsync());
    }

    [Fact]
    public async Task DeleteAsync_removes_entity_from_database()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        RepositorySqliteTestSupport.SeedRepoEntities(scope.Context);
        var entity = await scope.Context.RepoEntities.SingleAsync(x => x.Id == 1);
        var sut = RepositorySqliteTestSupport.CreateEfBasicRepository(scope.Context);

        var rows = await sut.DeleteAsync(entity);

        Assert.Equal(1, rows);
        Assert.False(await scope.Context.RepoEntities.AnyAsync(x => x.Id == 1));
    }

    [Fact]
    public async Task DeleteRangeAsync_removes_entities_from_database()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        RepositorySqliteTestSupport.SeedRepoEntities(scope.Context);
        var entities = await scope.Context.RepoEntities.Where(x => x.Id <= 2).ToListAsync();
        var sut = RepositorySqliteTestSupport.CreateEfBasicRepository(scope.Context);

        var rows = await sut.DeleteRangeAsync(entities);

        Assert.Equal(2, rows);
        Assert.Equal([3L], await scope.Context.RepoEntities.OrderBy(x => x.Id).Select(x => x.Id).ToListAsync());
    }

    [Fact]
    public async Task DeleteAsync_removes_untracked_entity_by_key()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        RepositorySqliteTestSupport.SeedRepoEntities(scope.Context);
        scope.Context.ChangeTracker.Clear();
        var sut = RepositorySqliteTestSupport.CreateEfBasicRepository(scope.Context);

        var rows = await sut.DeleteAsync(new RepoEntity { Id = 1 });

        Assert.Equal(1, rows);
        Assert.False(await scope.Context.RepoEntities.AsNoTracking().AnyAsync(x => x.Id == 1));
    }

    [Fact]
    public async Task DeleteRangeAsync_removes_untracked_entities_by_key()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        RepositorySqliteTestSupport.SeedRepoEntities(scope.Context);
        scope.Context.ChangeTracker.Clear();
        var sut = RepositorySqliteTestSupport.CreateEfBasicRepository(scope.Context);

        var rows = await sut.DeleteRangeAsync([new RepoEntity { Id = 1 }, new RepoEntity { Id = 2 }]);

        Assert.Equal(2, rows);
        Assert.Equal([3L], await scope.Context.RepoEntities.AsNoTracking().Select(x => x.Id).ToListAsync());
    }

    [Fact]
    public async Task DeleteAsync_rejects_untracked_soft_delete_entity()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        scope.Context.Add(new SoftDeleteRepoEntity { Id = 1, Name = "soft-deletable" });
        await scope.Context.SaveChangesAsync();
        scope.Context.ChangeTracker.Clear();
        var sut = new EfBasicRepository<SoftDeleteRepoEntity>(scope.Context);

        await Assert.ThrowsAsync<ArgumentException>(() => sut.DeleteAsync(new SoftDeleteRepoEntity { Id = 1 }));

        Assert.True(await scope.Context.SoftDeleteRepoEntities.IgnoreQueryFilters().AnyAsync(x => x.Id == 1 && !x.IsDeleted));
    }

    [Fact]
    public async Task DeleteRangeAsync_rejects_untracked_soft_delete_entities_before_changing_tracked_entities()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        scope.Context.SoftDeleteRepoEntities.AddRange(
            new SoftDeleteRepoEntity { Id = 1, Name = "soft-1" },
            new SoftDeleteRepoEntity { Id = 2, Name = "soft-2" });
        await scope.Context.SaveChangesAsync();
        scope.Context.ChangeTracker.Clear();
        var trackedEntity = await scope.Context.SoftDeleteRepoEntities.SingleAsync(x => x.Id == 1);
        var untrackedEntity = new SoftDeleteRepoEntity { Id = 2 };
        var repository = new EfBasicRepository<SoftDeleteRepoEntity>(scope.Context);

        await Assert.ThrowsAsync<ArgumentException>(() => repository.DeleteRangeAsync([trackedEntity, untrackedEntity]));

        Assert.Equal(EntityState.Unchanged, scope.Context.Entry(trackedEntity).State);
        Assert.Equal(
            [false, false],
            await scope.Context.SoftDeleteRepoEntities.IgnoreQueryFilters().OrderBy(x => x.Id).Select(x => x.IsDeleted).ToListAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Delete_soft_delete_discards_pending_property_changes_and_updates_audit_fields(bool range)
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        var entity = new AuditedSoftDeleteRepoEntity
        {
            Id = 1,
            Name = "original",
            CreateBy = 1,
            CreateTime = DateTime.UnixEpoch
        };
        scope.Context.Add(entity);
        await scope.Context.SaveChangesAsync();
        entity.Name = "unsaved-change";
        var repository = new EfBasicRepository<AuditedSoftDeleteRepoEntity>(scope.Context);
        var before = DateTime.Now.AddSeconds(-1);

        var rows = range
            ? await repository.DeleteRangeAsync([entity])
            : await repository.DeleteAsync(entity);

        scope.Context.ChangeTracker.Clear();
        var after = DateTime.Now.AddSeconds(1);
        var deleted = await scope.Context.AuditedSoftDeleteRepoEntities.IgnoreQueryFilters().SingleAsync(x => x.Id == 1);

        Assert.Equal(1, rows);
        Assert.Equal("original", deleted.Name);
        Assert.True(deleted.IsDeleted);
        Assert.Equal(99, deleted.ModifyBy);
        Assert.InRange(deleted.ModifyTime, before, after);
    }

    [Fact]
    public async Task SaveChanges_soft_deletes_entities_removed_directly_from_context()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        var entity = new SoftDeleteRepoEntity { Id = 1, Name = "soft-deletable" };
        scope.Context.Add(entity);
        await scope.Context.SaveChangesAsync();

        scope.Context.Remove(entity);
        await scope.Context.SaveChangesAsync();

        Assert.True(await scope.Context.SoftDeleteRepoEntities.IgnoreQueryFilters().AnyAsync(x => x.Id == 1 && x.IsDeleted));
    }

    [Fact]
    public async Task DeleteAsync_soft_delete_with_stale_concurrency_token_throws()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        var entity = new ConcurrencySoftDeleteRepoEntity { Id = 1, Name = "concurrent", RowVersion = [1] };
        scope.Context.Add(entity);
        await scope.Context.SaveChangesAsync();
        scope.Context.ChangeTracker.Clear();
        var sut = new EfBasicRepository<ConcurrencySoftDeleteRepoEntity>(scope.Context);
        var staleEntity = new ConcurrencySoftDeleteRepoEntity { Id = 1, Name = "concurrent", RowVersion = [0] };
        scope.Context.Attach(staleEntity);

        var exception = await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => sut.DeleteAsync(staleEntity));

        Assert.NotNull(exception);
        scope.Context.ChangeTracker.Clear();
        var storedEntity = await scope.Context.ConcurrencySoftDeleteRepoEntities.IgnoreQueryFilters().SingleAsync(x => x.Id == 1);
        Assert.False(storedEntity.IsDeleted);
    }

    [Fact]
    public async Task DeleteAsync_with_duplicate_tracked_instance_throws()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        RepositorySqliteTestSupport.SeedRepoEntities(scope.Context);
        var trackedEntity = await scope.Context.RepoEntities.SingleAsync(x => x.Id == 1);
        var sut = RepositorySqliteTestSupport.CreateEfBasicRepository(scope.Context);

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.DeleteAsync(new RepoEntity { Id = 1 }));

        Assert.Equal(EntityState.Unchanged, scope.Context.Entry(trackedEntity).State);
    }

    [Fact]
    public async Task DeleteAsync_with_added_entity_detaches_without_database_delete()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        var entity = new RepoEntity { Id = 99, Name = "not-persisted" };
        scope.Context.Add(entity);
        var sut = RepositorySqliteTestSupport.CreateEfBasicRepository(scope.Context);

        var rows = await sut.DeleteAsync(entity);

        Assert.Equal(0, rows);
        Assert.Equal(EntityState.Detached, scope.Context.Entry(entity).State);
        Assert.False(await scope.Context.RepoEntities.AsNoTracking().AnyAsync(x => x.Id == 99));
    }

    [Fact]
    public async Task GetAsync_without_navigation_property_returns_entity()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        RepositorySqliteTestSupport.SeedRepoEntities(scope.Context);
        scope.Context.ChangeTracker.Clear();
        var sut = RepositorySqliteTestSupport.CreateEfBasicRepository(scope.Context);

        var entity = await sut.GetAsync(1, (Expression<Func<RepoEntity, dynamic>>?)null);

        Assert.NotNull(entity);
        Assert.Equal("entity-1", entity!.Name);
        Assert.NotEmpty(scope.Context.ChangeTracker.Entries<RepoEntity>());
    }

    [Fact]
    public async Task GetAsync_with_navigation_property_includes_related_entity()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        RepositorySqliteTestSupport.SeedRepoEntities(scope.Context);
        scope.Context.ChangeTracker.Clear();
        var sut = RepositorySqliteTestSupport.CreateEfBasicRepository(scope.Context);

        var entity = await sut.GetAsync(1, x => x.Category!);

        Assert.NotNull(entity);
        Assert.NotNull(entity!.Category);
        Assert.Equal("cat-a", entity.Category!.Name);
    }

    [Fact]
    public async Task GetRequiredAsync_returns_entity_when_present()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        RepositorySqliteTestSupport.SeedRepoEntities(scope.Context);
        var sut = RepositorySqliteTestSupport.CreateEfBasicRepository(scope.Context);

        var entity = await sut.GetRequiredAsync(2, x => x.Category!);

        Assert.Equal(2, entity.Id);
        Assert.Equal("cat-b", entity.Category!.Name);
    }

    [Fact]
    public async Task GetRequiredAsync_when_missing_throws_invalid_data_exception()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        RepositorySqliteTestSupport.SeedRepoEntities(scope.Context);
        var sut = RepositorySqliteTestSupport.CreateEfBasicRepository(scope.Context);

        var ex = await Assert.ThrowsAsync<InvalidDataException>(() => sut.GetRequiredAsync(999));

        Assert.Equal("The entity with id 999 was not found.", ex.Message);
    }

    [Fact]
    public async Task GetAsync_with_navigation_collection_null_delegates_to_simple_lookup()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        RepositorySqliteTestSupport.SeedRepoEntities(scope.Context);
        scope.Context.ChangeTracker.Clear();
        var sut = RepositorySqliteTestSupport.CreateEfBasicRepository(scope.Context);

        var entity = await sut.GetAsync(1, navigationPropertyPaths: null);

        Assert.NotNull(entity);
        Assert.Equal("entity-1", entity!.Name);
        Assert.Null(entity.Category);
    }

    [Fact]
    public async Task GetAsync_with_single_navigation_path_collection_uses_single_include_branch()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        RepositorySqliteTestSupport.SeedRepoEntities(scope.Context);
        scope.Context.ChangeTracker.Clear();
        var sut = RepositorySqliteTestSupport.CreateEfBasicRepository(scope.Context);

        var entity = await sut.GetAsync(2, new Expression<Func<RepoEntity, dynamic>>[] { x => x.Category! });

        Assert.NotNull(entity);
        Assert.NotNull(entity!.Category);
        Assert.Equal("cat-b", entity.Category!.Name);
    }

    [Fact]
    public async Task GetAsync_with_multiple_navigation_paths_collection_uses_multi_include_branch()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        RepositorySqliteTestSupport.SeedRepoEntities(scope.Context);
        scope.Context.ChangeTracker.Clear();
        var sut = RepositorySqliteTestSupport.CreateEfBasicRepository(scope.Context);

        var entity = await sut.GetAsync(2, new Expression<Func<RepoEntity, dynamic>>[] { x => x.Category!, x => x.Category! });

        Assert.NotNull(entity);
        Assert.NotNull(entity!.Category);
        Assert.Equal("cat-b", entity.Category!.Name);
    }

    [Fact]
    public async Task GetAsync_enumerates_navigation_paths_only_once()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        RepositorySqliteTestSupport.SeedRepoEntities(scope.Context);
        scope.Context.ChangeTracker.Clear();
        var sut = RepositorySqliteTestSupport.CreateEfBasicRepository(scope.Context);
        var paths = new SingleUseEnumerable<Expression<Func<RepoEntity, dynamic>>>(
        [
            x => x.Category!,
            x => x.Category!
        ]);

        var entity = await sut.GetAsync(2, paths);

        Assert.NotNull(entity);
        Assert.Equal("cat-b", entity!.Category!.Name);
    }

    private sealed class SingleUseEnumerable<T>(IReadOnlyCollection<T> items) : IEnumerable<T>
    {
        private bool _enumerated;

        public IEnumerator<T> GetEnumerator()
        {
            if (_enumerated)
            {
                throw new InvalidOperationException("The enumerable was enumerated more than once.");
            }

            _enumerated = true;
            return items.GetEnumerator();
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
