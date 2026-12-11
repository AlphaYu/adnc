using System.Linq.Expressions;
using Adnc.Infra.Repository.EfCore.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Adnc.Infra.Repository.EfCore.Tests;

public class EfBasicRepositoryTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Remove_physically_deletes_soft_deletable_entities_and_saves_other_changes(bool range)
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        var entity = new SoftDeleteRepoEntity { Id = 1, Name = "soft-deletable" };
        var other = new OtherRepoEntity { Id = 2, Name = "before" };
        scope.Context.AddRange(entity, other);
        await scope.Context.SaveChangesAsync();
        other.Name = "changed";
        var repository = new EfBasicRepository<SoftDeleteRepoEntity>(scope.Context);

        var rows = range ? await repository.RemoveRangeAsync([entity]) : await repository.RemoveAsync(entity);

        Assert.Equal(2, rows);
        Assert.Equal(EntityState.Detached, scope.Context.Entry(entity).State);
        Assert.False(await scope.Context.SoftDeleteRepoEntities.IgnoreQueryFilters().AnyAsync(x => x.Id == 1));
        Assert.Equal("changed", await scope.Context.OtherRepoEntities.AsNoTracking().Where(x => x.Id == 2).Select(x => x.Name).SingleAsync());
    }

    [Fact]
    public async Task RemoveAsync_removes_entity_from_database()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        RepositorySqliteTestSupport.SeedRepoEntities(scope.Context);
        var entity = await scope.Context.RepoEntities.SingleAsync(x => x.Id == 1);
        var sut = RepositorySqliteTestSupport.CreateEfBasicRepository(scope.Context);

        var rows = await sut.RemoveAsync(entity);

        Assert.Equal(1, rows);
        Assert.False(await scope.Context.RepoEntities.AnyAsync(x => x.Id == 1));
    }

    [Fact]
    public async Task RemoveRangeAsync_removes_entities_from_database()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        RepositorySqliteTestSupport.SeedRepoEntities(scope.Context);
        var entities = await scope.Context.RepoEntities.Where(x => x.Id <= 2).ToListAsync();
        var sut = RepositorySqliteTestSupport.CreateEfBasicRepository(scope.Context);

        var rows = await sut.RemoveRangeAsync(entities);

        Assert.Equal(2, rows);
        Assert.Equal([3L], await scope.Context.RepoEntities.OrderBy(x => x.Id).Select(x => x.Id).ToListAsync());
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
}
