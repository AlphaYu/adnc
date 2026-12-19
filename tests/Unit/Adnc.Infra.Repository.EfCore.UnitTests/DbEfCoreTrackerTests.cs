using Adnc.Shared.Application.Trackers;
using Adnc.Shared.Repository.EfCoreEntities;
using Adnc.Infra.Repository.EfCore;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using YitterIdGenerater = Adnc.Infra.IdGenerater.Yitter.IdGenerater;

namespace Adnc.Infra.Repository.EfCore.UnitTests;

public class DbEfCoreTrackerTests
{
    static DbEfCoreTrackerTests()
    {
        if (YitterIdGenerater.CurrentWorkerId < 0)
        {
            YitterIdGenerater.SetWorkerId(1);
        }
    }

    [Fact]
    public async Task TryAcquireAsync_first_consumer_claim_returns_true_and_persists_tracker_row()
    {
        using var scope = CreateScope();
        var sut = new DbEFCoreTracker<TestEventTracker>(RepositorySqliteTestSupport.CreateEfRepository<TestEventTracker>(scope.Context));

        var acquired = await sut.TryAcquireAsync(1001, "tracker-a");

        Assert.True(acquired);
        Assert.Equal(1, await scope.Context.EventTrackers.CountAsync());
        Assert.Equal((1001L, "tracker-a"), await scope.Context.EventTrackers.Select(x => new ValueTuple<long, string>(x.EventId, x.TrackerName)).SingleAsync());
    }

    [Fact]
    public async Task TryAcquireAsync_duplicate_consumer_claim_returns_false_without_inserting_second_row()
    {
        using var scope = CreateScope();
        var sut = new DbEFCoreTracker<TestEventTracker>(RepositorySqliteTestSupport.CreateEfRepository<TestEventTracker>(scope.Context));

        var firstAcquire = await sut.TryAcquireAsync(1001, "tracker-a");
        var secondAcquire = await sut.TryAcquireAsync(1001, "tracker-a");

        Assert.True(firstAcquire);
        Assert.False(secondAcquire);
        Assert.Equal(1, await scope.Context.EventTrackers.CountAsync());
    }

    private static SqliteTrackerScope CreateScope()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();

        var context = new TrackerSqliteDbContext(
            new DbContextOptionsBuilder<TrackerSqliteDbContext>()
                .UseSqlite(connection)
                .Options);

        context.Database.EnsureCreated();
        return new SqliteTrackerScope(connection, context);
    }
}

internal sealed class SqliteTrackerScope(SqliteConnection connection, TrackerSqliteDbContext context) : IDisposable
{
    public TrackerSqliteDbContext Context { get; } = context;

    public void Dispose()
    {
        Context.Dispose();
        connection.Dispose();
    }
}

internal sealed class TrackerSqliteDbContext(DbContextOptions<TrackerSqliteDbContext> options)
    : AdncDbContext(options, new NullModelConfigurationContributor(), TestDefaults.CreateOperater())
{
    public DbSet<TestEventTracker> EventTrackers => Set<TestEventTracker>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TestEventTracker>(builder =>
        {
            builder.ToTable("TestEventTrackers");
            builder.Property(x => x.TrackerName).HasMaxLength(BaseEventTracker.TrackerName_MaxLength);
            builder.HasIndex(x => new { x.EventId, x.TrackerName }, "uk_eventid_trackername").IsUnique();
        });
    }
}

public sealed class TestEventTracker : BaseEventTracker;
