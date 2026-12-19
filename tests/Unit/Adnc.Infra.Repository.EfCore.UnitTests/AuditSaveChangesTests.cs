using Adnc.Infra.Repository.EfCore;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Adnc.Infra.Repository.EfCore.UnitTests;

public sealed class AuditSaveChangesTests
{
    [Theory]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(2, true)]
    [InlineData(3, true)]
    [InlineData(1, false)]
    [InlineData(3, false)]
    public async Task Save_entry_points_audit_added_and_modified_entities_once(int entryPoint, bool acceptChanges)
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var operater = TestDefaults.CreateOperater();
        var options = new DbContextOptionsBuilder<AuditTestContext>().UseSqlite(connection).Options;
        using var context = new AuditTestContext(options, operater);
        await context.Database.EnsureCreatedAsync();
        var basic = new BasicAuditTestEntity { Id = 1 };
        var full = new AuditedRepoEntity { Id = 2, Name = "initial" };
        context.AddRange(basic, full);
        var before = DateTime.Now.AddSeconds(-1);

        Assert.Equal(2, await SaveAsync(context, entryPoint, acceptChanges));
        var after = DateTime.Now.AddSeconds(1);
        Assert.Equal(1, context.AuditCalls);
        Assert.Equal(99, basic.CreateBy);
        Assert.InRange(basic.CreateTime, before, after);
        Assert.Equal(99, full.CreateBy);
        Assert.InRange(full.CreateTime, before, after);
        Assert.Equal(99, full.ModifyBy);
        Assert.InRange(full.ModifyTime, before, after);
        Assert.Equal(acceptChanges ? EntityState.Unchanged : EntityState.Added, context.Entry(full).State);

        context.ChangeTracker.Clear();
        basic = await context.Set<BasicAuditTestEntity>().SingleAsync();
        full = await context.Set<AuditedRepoEntity>().SingleAsync();
        var createTime = full.CreateTime;
        var basicCreateTime = basic.CreateTime;
        operater.Id = 123;
        full.Name = "changed";
        basic.Name = "changed";
        before = DateTime.Now.AddSeconds(-1);

        Assert.Equal(2, await SaveAsync(context, entryPoint, acceptChanges));
        after = DateTime.Now.AddSeconds(1);
        Assert.Equal(2, context.AuditCalls);
        Assert.Equal(99, full.CreateBy);
        Assert.Equal(createTime, full.CreateTime);
        Assert.Equal(123, full.ModifyBy);
        Assert.InRange(full.ModifyTime, before, after);
        Assert.Equal(99, basic.CreateBy);
        Assert.Equal(basicCreateTime, basic.CreateTime);
        Assert.Equal(acceptChanges ? EntityState.Unchanged : EntityState.Modified, context.Entry(full).State);

        context.ChangeTracker.Clear();
        var saved = await context.Set<AuditedRepoEntity>().SingleAsync();
        Assert.Equal("changed", saved.Name);
        Assert.Equal(123, saved.ModifyBy);
        Assert.Equal(createTime, saved.CreateTime);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Async_save_passes_cancellation_token_to_ef(bool explicitAcceptChanges)
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AuditTestContext>().UseSqlite(connection).Options;
        using var context = new AuditTestContext(options, TestDefaults.CreateOperater());
        await context.Database.EnsureCreatedAsync();
        context.Add(new AuditedRepoEntity { Id = 1, Name = "cancelled" });
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => explicitAcceptChanges
            ? context.SaveChangesAsync(true, cancellation.Token)
            : context.SaveChangesAsync(cancellation.Token));

        Assert.Equal(1, context.AuditCalls);
        context.ChangeTracker.Clear();
        Assert.Empty(await context.Set<AuditedRepoEntity>().ToListAsync());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task Save_does_not_change_audit_fields_on_unchanged_or_deleted_entities(int entryPoint)
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var operater = TestDefaults.CreateOperater();
        var options = new DbContextOptionsBuilder<AuditTestContext>().UseSqlite(connection).Options;
        using var context = new AuditTestContext(options, operater);
        await context.Database.EnsureCreatedAsync();
        context.AddRange(
            new AuditedRepoEntity { Id = 1, Name = "unchanged" },
            new AuditedRepoEntity { Id = 2, Name = "deleted" });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        var unchanged = await context.Set<AuditedRepoEntity>().SingleAsync(x => x.Id == 1);
        var deleted = await context.Set<AuditedRepoEntity>().SingleAsync(x => x.Id == 2);
        var previousModifyTime = unchanged.ModifyTime;
        var deletedModifyTime = deleted.ModifyTime;
        context.Remove(deleted);
        operater.Id = 123;

        Assert.Equal(1, await SaveAsync(context, entryPoint, true));

        Assert.Equal(99, unchanged.ModifyBy);
        Assert.Equal(previousModifyTime, unchanged.ModifyTime);
        Assert.Equal(99, deleted.ModifyBy);
        Assert.Equal(deletedModifyTime, deleted.ModifyTime);
        Assert.Equal(2, context.AuditCalls);
    }

    private static Task<int> SaveAsync(AuditTestContext context, int entryPoint, bool acceptChanges) => entryPoint switch
    {
        0 => Task.FromResult(context.SaveChanges()),
        1 => Task.FromResult(context.SaveChanges(acceptChanges)),
        2 => context.SaveChangesAsync(),
        3 => context.SaveChangesAsync(acceptChanges),
        _ => throw new ArgumentOutOfRangeException(nameof(entryPoint))
    };

    private sealed class AuditTestContext(DbContextOptions<AuditTestContext> options, Operater operater)
        : AdncDbContext(options, new NullModelConfigurationContributor(), operater)
    {
        public int AuditCalls { get; private set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<BasicAuditTestEntity>();
            modelBuilder.Entity<AuditedRepoEntity>();
        }

        protected override void SetAuditFields()
        {
            AuditCalls++;
            base.SetAuditFields();
        }
    }

    private sealed class BasicAuditTestEntity : Entity, IBasicAuditInfo
    {
        public string Name { get; set; } = string.Empty;
        public long CreateBy { get; set; }
        public DateTime CreateTime { get; set; }
    }
}
