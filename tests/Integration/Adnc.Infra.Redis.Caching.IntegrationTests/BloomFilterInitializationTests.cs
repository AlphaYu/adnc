using System.Reflection;
using Adnc.Infra.Redis.Caching.Core.BloomFilter;

namespace Adnc.Infra.Redis.Caching.IntegrationTests;

public sealed class BloomFilterInitializationTests
{
    [Fact]
    public async Task Failed_lock_is_retried_before_observing_another_instances_filter()
    {
        var (filter, redis, locker) = CreateFilter(["one"]);
        locker.OnLock = () =>
        {
            redis.Exists = true;
            return locker.LockCalls == 1 ? (false, string.Empty) : (true, "lock");
        };

        await filter.InitAsync();

        Assert.Equal(2, locker.LockCalls);
        Assert.Equal(["lock"], locker.UnlockedValues);
        Assert.All(locker.AutoRenewals, Assert.True);
        Assert.Equal(0, redis.Reservations);
        Assert.Equal(0, redis.Additions);
    }

    [Fact]
    public async Task Acquired_lock_rechecks_filter_before_initializing()
    {
        var (filter, redis, locker) = CreateFilter(["one"]);
        locker.OnLock = () =>
        {
            redis.Exists = true;
            return (true, "lock");
        };

        await filter.InitAsync();

        Assert.Equal(["lock"], locker.UnlockedValues);
        Assert.Equal(0, redis.Reservations);
        Assert.Equal(0, redis.Additions);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task New_filter_is_reserved_even_when_initial_values_are_empty(bool hasValues)
    {
        var (filter, redis, locker) = CreateFilter(hasValues ? ["one"] : []);
        locker.OnLock = () => (true, "lock");

        await filter.InitAsync();

        Assert.Equal(1, redis.Reservations);
        Assert.Equal(hasValues ? 1 : 0, redis.Additions);
        Assert.Equal(["lock"], locker.UnlockedValues);
    }

    [Fact]
    public async Task Failed_reservation_releases_acquired_lock()
    {
        var (filter, redis, locker) = CreateFilter(["one"]);
        redis.FailReservation = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => filter.InitAsync());

        Assert.Equal(["lock"], locker.UnlockedValues);
        Assert.Equal(0, redis.Additions);
    }

    private static (TestBloomFilter Filter, RedisProviderStub Redis, LockerStub Locker) CreateFilter(string[] values)
    {
        var redis = DispatchProxy.Create<IRedisProvider, RedisProviderStub>();
        var locker = DispatchProxy.Create<IDistributedLocker, LockerStub>();
        return (new TestBloomFilter(new Lazy<IRedisProvider>(() => redis), new Lazy<IDistributedLocker>(() => locker), values),
            (RedisProviderStub)redis, (LockerStub)locker);
    }

    private sealed class TestBloomFilter(Lazy<IRedisProvider> redis, Lazy<IDistributedLocker> locker, string[] values)
        : AbstractBloomFilter(redis, locker)
    {
        public override string Name => "test";
        public override double ErrorRate => 0.001;
        public override int Capacity => 100;
        public override Task InitAsync() => InitAsync(values);
    }

    public class RedisProviderStub : DispatchProxy
    {
        public bool Exists { get; set; }
        public bool FailReservation { get; set; }
        public int Reservations { get; private set; }
        public int Additions { get; private set; }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            switch (targetMethod?.Name)
            {
                case nameof(IRedisProvider.KeyExistsAsync):
                    return Task.FromResult(Exists);
                case nameof(IRedisProvider.BfReserveAsync):
                    Reservations++;
                    if (FailReservation)
                    {
                        return Task.FromException(new InvalidOperationException("reservation failed"));
                    }
                    Exists = true;
                    return Task.CompletedTask;
                case nameof(IRedisProvider.BfAddAsync):
                    Additions++;
                    return Task.FromResult(new bool[((IEnumerable<string>)args![1]!).Count()]);
                default:
                    throw new NotSupportedException(targetMethod?.Name);
            }
        }
    }

    public class LockerStub : DispatchProxy
    {
        public Func<(bool Success, string LockValue)> OnLock { get; set; } = () => (true, "lock");
        public int LockCalls { get; private set; }
        public List<bool> AutoRenewals { get; } = [];
        public List<string> UnlockedValues { get; } = [];

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            switch (targetMethod?.Name)
            {
                case nameof(IDistributedLocker.LockAsync):
                    LockCalls++;
                    AutoRenewals.Add((bool)args![2]!);
                    return Task.FromResult(OnLock());
                case nameof(IDistributedLocker.SafedUnLockAsync):
                    UnlockedValues.Add((string)args![1]!);
                    return Task.FromResult(true);
                default:
                    throw new NotSupportedException(targetMethod?.Name);
            }
        }
    }
}
