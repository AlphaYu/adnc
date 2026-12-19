using Adnc.Infra.Repository;
using Microsoft.EntityFrameworkCore;

namespace Adnc.Infra.Repository.EfCore.UnitTests;

public sealed class RepositorySaveScopeTests
{
    [Theory]
    [InlineData("insert")]
    [InlineData("insert-range")]
    [InlineData("update")]
    [InlineData("update-range")]
    public async Task Save_methods_persist_other_pending_changes_and_return_context_total(string operation)
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        var target = new RepoEntity { Id = 1, Name = "before" };
        var other = new OtherRepoEntity { Id = 2, Name = "other-before" };
        scope.Context.AddRange(target, other);
        await scope.Context.SaveChangesAsync();
        other.Name = "other-after";
        IEfRepository<RepoEntity> repository = RepositorySqliteTestSupport.CreateEfRepository<RepoEntity>(scope.Context);
        int saved;

        switch (operation)
        {
            case "insert":
                saved = await repository.InsertAsync(new RepoEntity { Id = 3, Name = "inserted" });
                break;
            case "insert-range":
                saved = await repository.InsertRangeAsync([new RepoEntity { Id = 3, Name = "inserted" }]);
                break;
            case "update":
                target.Name = "updated";
                saved = await repository.UpdateAsync(target);
                break;
            case "update-range":
                target.Name = "updated";
                saved = await repository.UpdateRangeAsync([target]);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(operation));
        }

        Assert.Equal(2, saved);
        scope.Context.ChangeTracker.Clear();
        Assert.Equal("other-after", await scope.Context.OtherRepoEntities.Select(x => x.Name).SingleAsync());
        var id = operation.StartsWith("insert", StringComparison.Ordinal) ? 3 : 1;
        var expectedName = id == 3 ? "inserted" : "updated";
        Assert.Equal(expectedName, await scope.Context.RepoEntities.Where(x => x.Id == id).Select(x => x.Name).SingleAsync());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Empty_range_still_saves_other_pending_changes(bool insert)
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        var other = new OtherRepoEntity { Id = 2, Name = "before" };
        scope.Context.Add(other);
        await scope.Context.SaveChangesAsync();
        other.Name = "after";
        IEfRepository<RepoEntity> repository = RepositorySqliteTestSupport.CreateEfRepository<RepoEntity>(scope.Context);

        var saved = insert
            ? await repository.InsertRangeAsync([])
            : await repository.UpdateRangeAsync([]);

        Assert.Equal(1, saved);
        scope.Context.ChangeTracker.Clear();
        Assert.Equal("after", await scope.Context.OtherRepoEntities.Select(x => x.Name).SingleAsync());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Unchanged_update_still_saves_other_pending_changes(bool range)
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        var target = new RepoEntity { Id = 1, Name = "unchanged" };
        var other = new OtherRepoEntity { Id = 2, Name = "before" };
        scope.Context.AddRange(target, other);
        await scope.Context.SaveChangesAsync();
        other.Name = "after";
        IEfRepository<RepoEntity> repository = RepositorySqliteTestSupport.CreateEfRepository<RepoEntity>(scope.Context);

        var saved = range
            ? await repository.UpdateRangeAsync([target])
            : await repository.UpdateAsync(target);

        Assert.Equal(1, saved);
        scope.Context.ChangeTracker.Clear();
        Assert.Equal("unchanged", await scope.Context.RepoEntities.Select(x => x.Name).SingleAsync());
        Assert.Equal("after", await scope.Context.OtherRepoEntities.Select(x => x.Name).SingleAsync());
    }

    [Fact]
    public async Task Save_participates_in_explicit_transaction_without_committing_it()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        var other = new OtherRepoEntity { Id = 2, Name = "before" };
        scope.Context.Add(other);
        await scope.Context.SaveChangesAsync();
        other.Name = "after";
        IEfRepository<RepoEntity> repository = RepositorySqliteTestSupport.CreateEfRepository<RepoEntity>(scope.Context);
        await using var transaction = await scope.Context.Database.BeginTransactionAsync();

        Assert.Equal(2, await repository.InsertAsync(new RepoEntity { Id = 1, Name = "inserted" }));
        Assert.Same(transaction, scope.Context.Database.CurrentTransaction);
        Assert.Equal("after", await scope.Context.OtherRepoEntities.AsNoTracking().Select(x => x.Name).SingleAsync());
        await transaction.RollbackAsync();
        scope.Context.ChangeTracker.Clear();

        Assert.Equal("before", await scope.Context.OtherRepoEntities.Select(x => x.Name).SingleAsync());
        Assert.False(await scope.Context.RepoEntities.AnyAsync());
    }
}
