using Adnc.Infra.Repository.Dapper;
using Adnc.Infra.Repository.EfCore;
using Adnc.Infra.Repository.EfCore.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Adnc.Infra.Repository.EfCore.Tests;

internal static class RepositorySqliteTestSupport
{
    public static SqliteScope<RepositorySqliteDbContext> CreateScope()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();

        var context = new RepositorySqliteDbContext(
            new DbContextOptionsBuilder<RepositorySqliteDbContext>()
                .UseSqlite(connection)
                .Options);

        context.Database.EnsureCreated();
        return new SqliteScope<RepositorySqliteDbContext>(connection, context);
    }

    public static SqliteScope<ThrowingDeleteDbContext> CreateThrowingDeleteScope()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();

        var context = new ThrowingDeleteDbContext(
            new DbContextOptionsBuilder<ThrowingDeleteDbContext>()
                .UseSqlite(connection)
                .Options);

        context.Database.EnsureCreated();
        return new SqliteScope<ThrowingDeleteDbContext>(connection, context);
    }

    public static EfRepository<TEntity> CreateEfRepository<TEntity>(AdncDbContext dbContext, IAdoQuerierRepository? adoQuerier = null)
        where TEntity : EfEntity, new()
        => new(dbContext, TestDefaults.CreateOperater(), adoQuerier);

    public static EfBasicRepository<RepoEntity> CreateEfBasicRepository(AdncDbContext dbContext) => new(dbContext);

    public static void SeedRepoEntities(RepositorySqliteDbContext context)
    {
        context.Categories.AddRange(
            new RepoCategory { Id = 1, Name = "cat-a" },
            new RepoCategory { Id = 2, Name = "cat-b" });

        context.RepoEntities.AddRange(
            new RepoEntity { Id = 1, Name = "entity-1", Score = 10, CategoryId = 1 },
            new RepoEntity { Id = 2, Name = "entity-2", Score = 20, CategoryId = 2 },
            new RepoEntity { Id = 3, Name = "entity-3", Score = 30, CategoryId = 2 });

        context.SaveChanges();
    }

    public static void SeedOtherEntities(RepositorySqliteDbContext context)
    {
        context.OtherRepoEntities.AddRange(
            new OtherRepoEntity { Id = 1, Name = "other-1" },
            new OtherRepoEntity { Id = 2, Name = "other-2" });

        context.SaveChanges();
    }
}

internal sealed class SqliteScope<TContext>(SqliteConnection connection, TContext context) : IDisposable
    where TContext : DbContext
{
    public TContext Context { get; } = context;

    public void Dispose()
    {
        Context.Dispose();
        connection.Dispose();
    }
}

internal class RepositorySqliteDbContext(DbContextOptions options)
    : AdncDbContext(options, new NullEntityInfo(), TestDefaults.CreateOperater())
{
    public DbSet<RepoEntity> RepoEntities => Set<RepoEntity>();

    public DbSet<OtherRepoEntity> OtherRepoEntities => Set<OtherRepoEntity>();

    public DbSet<RepoCategory> Categories => Set<RepoCategory>();

    public DbSet<SoftDeleteRepoEntity> SoftDeleteRepoEntities => Set<SoftDeleteRepoEntity>();

    public DbSet<AuditedSoftDeleteRepoEntity> AuditedSoftDeleteRepoEntities => Set<AuditedSoftDeleteRepoEntity>();

    public DbSet<AuditedRepoEntity> AuditedRepoEntities => Set<AuditedRepoEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RepoEntity>(builder =>
        {
            builder.ToTable("RepoEntities");
            builder.Property(x => x.Name).IsRequired();
            builder.HasOne(x => x.Category).WithMany(x => x.Entities).HasForeignKey(x => x.CategoryId);
        });

        modelBuilder.Entity<OtherRepoEntity>(builder =>
        {
            builder.ToTable("OtherRepoEntities");
            builder.Property(x => x.Name).IsRequired();
        });

        modelBuilder.Entity<RepoCategory>(builder =>
        {
            builder.ToTable("RepoCategories");
            builder.Property(x => x.Name).IsRequired();
        });

        modelBuilder.Entity<SoftDeleteRepoEntity>(builder =>
        {
            builder.ToTable("SoftDeleteRepoEntities");
            builder.Property(x => x.Name).IsRequired();
        });

        modelBuilder.Entity<AuditedSoftDeleteRepoEntity>(builder =>
        {
            builder.ToTable("AuditedSoftDeleteRepoEntities");
            builder.Property(x => x.Name).IsRequired();
        });

        modelBuilder.Entity<AuditedRepoEntity>(builder =>
        {
            builder.ToTable("AuditedRepoEntities");
            builder.Property(x => x.Name).IsRequired();
        });
    }
}

internal sealed class ThrowingDeleteDbContext(DbContextOptions<ThrowingDeleteDbContext> options) : RepositorySqliteDbContext(options)
{
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        if (ChangeTracker.Entries<RepoEntity>().Any(x => x.State == EntityState.Deleted))
        {
            throw new DbUpdateConcurrencyException("Simulated concurrency");
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}

public sealed class RepoEntity : EfEntity
{
    public string Name { get; set; } = string.Empty;

    public int Score { get; set; }

    public long? CategoryId { get; set; }

    public RepoCategory? Category { get; set; }
}

public sealed class RepoCategory : EfEntity
{
    public string Name { get; set; } = string.Empty;

    public List<RepoEntity> Entities { get; set; } = [];
}

public sealed class OtherRepoEntity : EfEntity
{
    public string Name { get; set; } = string.Empty;
}

public sealed class SoftDeleteRepoEntity : EfEntity, ISoftDelete
{
    public string Name { get; set; } = string.Empty;

    public bool IsDeleted { get; set; }
}

public sealed class AuditedSoftDeleteRepoEntity : EfEntity, ISoftDelete, IFullAuditInfo
{
    public string Name { get; set; } = string.Empty;

    public bool IsDeleted { get; set; }

    public long CreateBy { get; set; }

    public DateTime CreateTime { get; set; }

    public long ModifyBy { get; set; }

    public DateTime ModifyTime { get; set; }
}

public sealed class AuditedRepoEntity : EfEntity, IFullAuditInfo
{
    public string Name { get; set; } = string.Empty;

    public int Score { get; set; }

    public long CreateBy { get; set; }

    public DateTime CreateTime { get; set; }

    public long ModifyBy { get; set; }

    public DateTime ModifyTime { get; set; }
}
