using Adnc.Infra.Repository;
using Adnc.Infra.Repository.EfCore;
using Adnc.Infra.Repository.EfCore.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Adnc.Infra.Repository.TestSupport;

public sealed class BulkAuditedSoftEntity : EfEntity, ISoftDelete, IFullAuditInfo
{
    public string Name { get; set; } = string.Empty;
    public bool IsDeleted { get; set; }
    public long CreateBy { get; set; }
    public DateTime CreateTime { get; set; }
    public long ModifyBy { get; set; }
    public DateTime ModifyTime { get; set; }
}

public sealed class BulkSoftEntity : EfEntity, ISoftDelete
{
    public string Name { get; set; } = string.Empty;
    public bool IsDeleted { get; set; }
}

public static class SoftDeleteBulkScenarios
{
    public static void Configure(ModelBuilder modelBuilder)
    {
        new AuditedConfiguration().Configure(modelBuilder.Entity<BulkAuditedSoftEntity>());
        new PlainConfiguration().Configure(modelBuilder.Entity<BulkSoftEntity>());
        modelBuilder.Entity<BulkAuditedSoftEntity>().ToTable("adnc_bulk_audited_soft_test_entities");
        modelBuilder.Entity<BulkSoftEntity>().ToTable("adnc_bulk_soft_test_entities");
        modelBuilder.Entity<BulkAuditedSoftEntity>().Property(x => x.Name).HasMaxLength(100).IsRequired();
        modelBuilder.Entity<BulkSoftEntity>().Property(x => x.Name).HasMaxLength(100).IsRequired();
    }

    public static async Task AuditedDeleteAsync(AdncDbContext context, Operater operater)
    {
        await SeedAuditedAsync(context);
        var target = await context.Set<BulkAuditedSoftEntity>().SingleAsync(x => x.Id == 1);
        var pending = await context.Set<BulkAuditedSoftEntity>().SingleAsync(x => x.Id == 3);
        pending.Name = "pending";
        var baseline = await SnapshotAsync(context);
        var repository = new EfRepository<BulkAuditedSoftEntity>(context, operater);
        var before = DateTime.Now.AddSeconds(-5);

        Assert.Equal(2, await repository.ExecuteDeleteAsync(x => x.Name.StartsWith("target")));
        Assert.Equal(0, await repository.ExecuteDeleteAsync(x => x.Name.StartsWith("target")));
        Assert.Equal(0, await repository.ExecuteDeleteAsync(x => x.Id == 999));

        var after = await SnapshotAsync(context);
        var visibleIds = await context.Set<BulkAuditedSoftEntity>().AsNoTracking().Select(x => x.Id).ToArrayAsync();
        Assert.Equal([3L], visibleIds);
        foreach (var id in new[] { 1L, 2L })
        {
            Assert.True(after[id].IsDeleted);
            Assert.Equal(operater.Id, after[id].ModifyBy);
            Assert.InRange(after[id].ModifyTime, before, DateTime.Now.AddSeconds(5));
            Assert.Equal(baseline[id].CreateBy, after[id].CreateBy);
            Assert.Equal(baseline[id].CreateTime, after[id].CreateTime);
            Assert.Equal(baseline[id].Name, after[id].Name);
        }
        AssertUnchanged(baseline[3], after[3]);
        AssertUnchanged(baseline[4], after[4]);
        Assert.False(target.IsDeleted);
        Assert.Equal(12, target.ModifyBy);
        Assert.Equal(new DateTime(2020, 1, 1), target.ModifyTime);
        Assert.Equal(EntityState.Unchanged, context.Entry(target).State);
        Assert.Equal("pending", pending.Name);
        Assert.Equal("other", after[3].Name);
    }

    public static async Task AuditedUpdateAsync(AdncDbContext context, Operater operater)
    {
        await SeedAuditedAsync(context);
        var target = await context.Set<BulkAuditedSoftEntity>().SingleAsync(x => x.Id == 1);
        var pending = await context.Set<BulkAuditedSoftEntity>().SingleAsync(x => x.Id == 3);
        pending.Name = "pending";
        var baseline = await SnapshotAsync(context);
        var repository = new EfRepository<BulkAuditedSoftEntity>(context, operater);
        var before = DateTime.Now.AddSeconds(-5);

        Assert.Equal(2, await repository.ExecuteUpdateAsync(
            x => x.Name.StartsWith("target"), setters => setters.SetProperty(x => x.Name, x => x.Name + "-updated")));
        Assert.Equal(0, await repository.ExecuteUpdateAsync(
            x => x.Id == 4, setters => setters.SetProperty(x => x.Name, "should-not-update")));
        Assert.Equal(0, await repository.ExecuteUpdateAsync(
            x => x.Id == 999, setters => setters.SetProperty(x => x.Name, "should-not-update")));

        var after = await SnapshotAsync(context);
        var visibleIds = await context.Set<BulkAuditedSoftEntity>().AsNoTracking().OrderBy(x => x.Id).Select(x => x.Id).ToArrayAsync();
        Assert.Equal([1L, 2L, 3L], visibleIds);
        foreach (var id in new[] { 1L, 2L })
        {
            Assert.Equal(baseline[id].Name + "-updated", after[id].Name);
            Assert.False(after[id].IsDeleted);
            Assert.Equal(operater.Id, after[id].ModifyBy);
            Assert.InRange(after[id].ModifyTime, before, DateTime.Now.AddSeconds(5));
            Assert.Equal(baseline[id].CreateBy, after[id].CreateBy);
            Assert.Equal(baseline[id].CreateTime, after[id].CreateTime);
        }
        AssertUnchanged(baseline[3], after[3]);
        AssertUnchanged(baseline[4], after[4]);
        Assert.Equal("target-1", target.Name);
        Assert.Equal(12, target.ModifyBy);
        Assert.Equal(new DateTime(2020, 1, 1), target.ModifyTime);
        Assert.Equal(EntityState.Unchanged, context.Entry(target).State);
        Assert.Equal("pending", pending.Name);
        Assert.Equal("other", after[3].Name);
    }

    public static async Task PlainUpdateAndDeleteAsync(AdncDbContext context, Operater operater)
    {
        context.AddRange(
            new BulkSoftEntity { Id = 1, Name = "target-1" },
            new BulkSoftEntity { Id = 2, Name = "target-2" },
            new BulkSoftEntity { Id = 3, Name = "other" },
            new BulkSoftEntity { Id = 4, Name = "target-deleted", IsDeleted = true });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        var repository = new EfRepository<BulkSoftEntity>(context, operater);

        Assert.Equal(2, await repository.ExecuteUpdateAsync(
            x => x.Name.StartsWith("target"), setters => setters.SetProperty(x => x.Name, x => x.Name + "-updated")));
        Assert.Equal(0, await repository.ExecuteUpdateAsync(x => x.Id == 4, setters => setters.SetProperty(x => x.Name, "unexpected")));
        Assert.Equal(2, await repository.ExecuteDeleteAsync(x => x.Name.EndsWith("-updated")));
        Assert.Equal(0, await repository.ExecuteDeleteAsync(x => x.Name.EndsWith("-updated")));
        Assert.Equal(0, await repository.ExecuteDeleteAsync(x => x.Id == 999));
        var visibleIds = await context.Set<BulkSoftEntity>().AsNoTracking().Select(x => x.Id).ToArrayAsync();
        Assert.Equal([3L], visibleIds);
        var all = await context.Set<BulkSoftEntity>().IgnoreQueryFilters().AsNoTracking().OrderBy(x => x.Id).ToArrayAsync();
        Assert.Equal(4, all.Length);
        Assert.Equal(["target-1-updated", "target-2-updated", "other", "target-deleted"], all.Select(x => x.Name).ToArray());
        Assert.Equal([true, true, false, true], all.Select(x => x.IsDeleted).ToArray());
    }

    public static async Task RollbackAsync(AdncDbContext context, Operater operater)
    {
        await SeedAuditedAsync(context);
        var baseline = await SnapshotAsync(context);
        var repository = new EfRepository<BulkAuditedSoftEntity>(context, operater);
        await using var transaction = await context.Database.BeginTransactionAsync();
        Assert.Equal(2, await repository.ExecuteUpdateAsync(x => x.Id <= 2, setters => setters.SetProperty(x => x.Name, "changed")));
        Assert.Equal(2, await repository.ExecuteDeleteAsync(x => x.Id <= 2));
        await transaction.RollbackAsync();
        var after = await SnapshotAsync(context);
        foreach (var id in baseline.Keys)
        {
            AssertUnchanged(baseline[id], after[id]);
        }
    }

    public static async Task UpdateSoftDeleteFlagAsync(AdncDbContext context, Operater operater)
    {
        await SeedAuditedAsync(context);
        var baseline = await SnapshotAsync(context);
        var repository = new EfRepository<BulkAuditedSoftEntity>(context, operater);
        var before = DateTime.Now.AddSeconds(-5);

        Assert.Equal(2, await repository.ExecuteUpdateAsync(
            x => x.Name.StartsWith("target"), setters => setters.SetProperty(x => x.IsDeleted, true)));
        var after = await SnapshotAsync(context);
        foreach (var id in new[] { 1L, 2L })
        {
            Assert.True(after[id].IsDeleted);
            Assert.Equal(operater.Id, after[id].ModifyBy);
            Assert.InRange(after[id].ModifyTime, before, DateTime.Now.AddSeconds(5));
            Assert.Equal(baseline[id].Name, after[id].Name);
            Assert.Equal(baseline[id].CreateBy, after[id].CreateBy);
            Assert.Equal(baseline[id].CreateTime, after[id].CreateTime);
        }
        AssertUnchanged(baseline[3], after[3]);
        AssertUnchanged(baseline[4], after[4]);
        Assert.Equal(0, await repository.ExecuteUpdateAsync(x => x.Id == 1, setters => setters.SetProperty(x => x.IsDeleted, false)));
        Assert.Equal(1, await context.Set<BulkAuditedSoftEntity>().IgnoreQueryFilters()
            .Where(x => x.Id == 1).ExecuteUpdateAsync(setters => setters.SetProperty(x => x.IsDeleted, false)));
        var visibleIds = await context.Set<BulkAuditedSoftEntity>().AsNoTracking().OrderBy(x => x.Id).Select(x => x.Id).ToArrayAsync();
        Assert.Equal([1L, 3L], visibleIds);
    }

    public static async Task CancellationAsync(AdncDbContext context, Operater operater)
    {
        await SeedAuditedAsync(context);
        var baseline = await SnapshotAsync(context);
        var repository = new EfRepository<BulkAuditedSoftEntity>(context, operater);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => repository.ExecuteDeleteAsync(x => x.Id <= 2, cancellation.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => repository.ExecuteUpdateAsync(
            x => x.Id <= 2, setters => setters.SetProperty(x => x.Name, "changed"), cancellation.Token));
        var after = await SnapshotAsync(context);
        foreach (var id in baseline.Keys)
        {
            AssertUnchanged(baseline[id], after[id]);
        }
    }

    private static async Task SeedAuditedAsync(AdncDbContext context)
    {
        context.AddRange(
            new BulkAuditedSoftEntity { Id = 1, Name = "target-1" },
            new BulkAuditedSoftEntity { Id = 2, Name = "target-2" },
            new BulkAuditedSoftEntity { Id = 3, Name = "other" },
            new BulkAuditedSoftEntity { Id = 4, Name = "target-deleted", IsDeleted = true });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        await context.Set<BulkAuditedSoftEntity>().IgnoreQueryFilters().ExecuteUpdateAsync(setters => setters
            .SetProperty(x => x.ModifyBy, 12)
            .SetProperty(x => x.ModifyTime, new DateTime(2020, 1, 1)));
    }

    private static async Task<Dictionary<long, BulkAuditedSoftEntity>> SnapshotAsync(AdncDbContext context)
        => await context.Set<BulkAuditedSoftEntity>().IgnoreQueryFilters().AsNoTracking().ToDictionaryAsync(x => x.Id);

    private static void AssertUnchanged(BulkAuditedSoftEntity expected, BulkAuditedSoftEntity actual)
    {
        Assert.Equal(expected.Name, actual.Name);
        Assert.Equal(expected.IsDeleted, actual.IsDeleted);
        Assert.Equal(expected.CreateBy, actual.CreateBy);
        Assert.Equal(expected.CreateTime, actual.CreateTime);
        Assert.Equal(expected.ModifyBy, actual.ModifyBy);
        Assert.Equal(expected.ModifyTime, actual.ModifyTime);
    }

    private sealed class AuditedConfiguration : AbstractEntityTypeConfiguration<BulkAuditedSoftEntity>;
    private sealed class PlainConfiguration : AbstractEntityTypeConfiguration<BulkSoftEntity>;
}
