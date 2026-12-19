using System.Linq.Expressions;
using Adnc.Infra.Repository;
using Adnc.Infra.Repository.EfCore;
using Adnc.Infra.Repository.EfCore.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Adnc.Infra.Repository.EfCore.UnitTests;

public sealed class DeleteByIdTests
{
    [Fact]
    public async Task IgnoreQueryFilters_includes_soft_deleted_entities()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<SoftDeleteContext>().UseSqlite(connection).Options;
        await using var context = new SoftDeleteContext(options);
        await context.Database.EnsureCreatedAsync();
        context.Add(new AuditedSoftDeleteRepoEntity
        {
            Id = 1,
            Name = "deleted",
            IsDeleted = true
        });
        await context.SaveChangesAsync();

        Assert.Null(await context.Set<AuditedSoftDeleteRepoEntity>().SingleOrDefaultAsync());
        var deleted = await context.Set<AuditedSoftDeleteRepoEntity>()
            .IgnoreQueryFilters()
            .SingleAsync();

        Assert.True(deleted.IsDeleted);
        Assert.Equal("deleted", deleted.Name);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Delete_by_id_soft_deletes_only_matching_visible_row_without_saving_tracked_changes(bool tracked)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<SoftDeleteContext>().UseSqlite(connection).Options;
        await using var context = new SoftDeleteContext(options);
        await context.Database.EnsureCreatedAsync();
        context.AddRange(
            new AuditedSoftDeleteRepoEntity { Id = 1, Name = "target" },
            new AuditedSoftDeleteRepoEntity { Id = 2, Name = "other" },
            new OtherRepoEntity { Id = 3, Name = "before" });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        var target = tracked ? await context.Set<AuditedSoftDeleteRepoEntity>().SingleAsync(x => x.Id == 1) : null;
        var other = await context.Set<OtherRepoEntity>().SingleAsync();
        other.Name = "pending";
        IEfRepository<AuditedSoftDeleteRepoEntity> repository = new EfRepository<AuditedSoftDeleteRepoEntity>(context, TestDefaults.CreateOperater());
        var before = DateTime.Now.AddSeconds(-1);

#pragma warning disable CS0618
        Assert.Equal(1, await repository.DeleteAsync(1));
        Assert.Equal(0, await repository.DeleteAsync(1));
        Assert.Equal(0, await repository.DeleteAsync(999));
#pragma warning restore CS0618

        Assert.False(await context.Set<AuditedSoftDeleteRepoEntity>().AsNoTracking().AnyAsync(x => x.Id == 1));
        var deleted = await context.Set<AuditedSoftDeleteRepoEntity>().IgnoreQueryFilters().AsNoTracking().SingleAsync(x => x.Id == 1);
        Assert.True(deleted.IsDeleted);
        Assert.Equal(99, deleted.ModifyBy);
        Assert.InRange(deleted.ModifyTime, before, DateTime.Now.AddSeconds(1));
        Assert.False(await context.Set<AuditedSoftDeleteRepoEntity>().AsNoTracking().Where(x => x.Id == 2).Select(x => x.IsDeleted).SingleAsync());
        Assert.Equal("before", await context.Set<OtherRepoEntity>().AsNoTracking().Where(x => x.Id == 3).Select(x => x.Name).SingleAsync());
        Assert.Equal("pending", other.Name);
        if (target is not null)
        {
            Assert.False(target.IsDeleted);
            Assert.Equal(EntityState.Unchanged, context.Entry(target).State);
        }
    }

    [Fact]
    public async Task Delete_by_id_propagates_database_errors_and_cancellation()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<SoftDeleteContext>().UseSqlite(connection).Options;
        await using var context = new SoftDeleteContext(options);
        IEfRepository<AuditedSoftDeleteRepoEntity> repository = new EfRepository<AuditedSoftDeleteRepoEntity>(context, TestDefaults.CreateOperater());
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();

#pragma warning disable CS0618
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => repository.DeleteAsync(1, cancelled.Token));
        await Assert.ThrowsAsync<SqliteException>(() => repository.DeleteAsync(1));
#pragma warning restore CS0618
    }

    [Fact]
    public async Task Delete_by_id_propagates_concurrency_exceptions_from_overridden_bulk_delete()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<SoftDeleteContext>().UseSqlite(connection).Options;
        await using var context = new SoftDeleteContext(options);
        IEfRepository<AuditedSoftDeleteRepoEntity> repository = new ConcurrencyFailingRepository(context);

#pragma warning disable CS0618
        var exception = await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => repository.DeleteAsync(1));
#pragma warning restore CS0618
        Assert.Equal("concurrency failure", exception.Message);
    }

    private sealed class SoftDeleteContext(DbContextOptions<SoftDeleteContext> options)
        : AdncDbContext(options, new NullModelConfigurationContributor(), TestDefaults.CreateOperater())
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            new SoftDeleteConfiguration().Configure(modelBuilder.Entity<AuditedSoftDeleteRepoEntity>());
            modelBuilder.Entity<OtherRepoEntity>();
        }
    }

    private sealed class SoftDeleteConfiguration : AbstractEntityTypeConfiguration<AuditedSoftDeleteRepoEntity>;

    private sealed class ConcurrencyFailingRepository(AdncDbContext context)
        : EfRepository<AuditedSoftDeleteRepoEntity>(context, TestDefaults.CreateOperater())
    {
        public override Task<int> ExecuteDeleteAsync(Expression<Func<AuditedSoftDeleteRepoEntity, bool>> whereExpression, CancellationToken cancellationToken = default)
            => throw new DbUpdateConcurrencyException("concurrency failure");
    }
}
