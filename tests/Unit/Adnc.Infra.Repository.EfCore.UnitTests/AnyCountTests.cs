namespace Adnc.Infra.Repository.EfCore.UnitTests;

public sealed class AnyCountTests
{
    [Fact]
    public async Task AnyAsync_returns_true_and_false_for_matching_predicates()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        RepositorySqliteTestSupport.SeedRepoEntities(scope.Context);
        var sut = RepositorySqliteTestSupport.CreateEfRepository<RepoEntity>(scope.Context);

        Assert.True(await sut.AnyAsync(x => x.Score >= 20));
        Assert.False(await sut.AnyAsync(x => x.Score > 100));
        Assert.True(await sut.AnyAsync(x => x.Id == 1, writeDb: true));
    }

    [Fact]
    public async Task CountAsync_returns_matching_row_count()
    {
        using var scope = RepositorySqliteTestSupport.CreateScope();
        RepositorySqliteTestSupport.SeedRepoEntities(scope.Context);
        var sut = RepositorySqliteTestSupport.CreateEfRepository<RepoEntity>(scope.Context);

        Assert.Equal(2, await sut.CountAsync(x => x.Score >= 20));
        Assert.Equal(0, await sut.CountAsync(x => x.Score > 100));
        Assert.Equal(3, await sut.CountAsync(x => x.Id > 0, writeDb: true));
    }
}
