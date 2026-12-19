using System.Reflection;
using Adnc.Infra.IdGenerater.Yitter;
using Adnc.Infra.Redis;
using Microsoft.Extensions.Logging.Abstractions;

namespace Adnc.Infra.IdGenerater.UnitTests;

public sealed class WorkerNodeTests
{
    [Fact]
    public async Task Initialization_does_not_write_when_lock_is_not_acquired()
    {
        var redis = DispatchProxy.Create<IRedisProvider, RedisProviderProxy>();
        var redisProxy = (RedisProviderProxy)(object)redis;
        redisProxy.KeyExistsResults.Enqueue(false);
        redisProxy.KeyExistsResults.Enqueue(true);
        var locker = DispatchProxy.Create<IDistributedLocker, DistributedLockerProxy>();
        var lockerProxy = (DistributedLockerProxy)(object)locker;
        lockerProxy.LockSuccess = false;
        var workerNode = new WorkerNode(
            NullLogger<WorkerNode>.Instance,
            redis,
            locker,
            "test");

        await workerNode.InitWorkerNodesAsync();

        Assert.Equal(0, redisProxy.ZAddCount);
        Assert.Equal(1, lockerProxy.LockCount);
        Assert.Equal(0, lockerProxy.UnlockCount);
    }

    [Fact]
    public async Task Initialization_rechecks_key_after_acquiring_lock()
    {
        var redis = DispatchProxy.Create<IRedisProvider, RedisProviderProxy>();
        var redisProxy = (RedisProviderProxy)(object)redis;
        redisProxy.KeyExistsResults.Enqueue(false);
        redisProxy.KeyExistsResults.Enqueue(true);
        var locker = DispatchProxy.Create<IDistributedLocker, DistributedLockerProxy>();
        var lockerProxy = (DistributedLockerProxy)(object)locker;
        lockerProxy.LockSuccess = true;
        var workerNode = new WorkerNode(
            NullLogger<WorkerNode>.Instance,
            redis,
            locker,
            "test");

        await workerNode.InitWorkerNodesAsync();

        Assert.Equal(0, redisProxy.ZAddCount);
        Assert.Equal(1, lockerProxy.UnlockCount);
    }

    private class RedisProviderProxy : DispatchProxy
    {
        public Queue<bool> KeyExistsResults { get; } = [];
        public int ZAddCount { get; private set; }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
            => targetMethod?.Name switch
            {
                nameof(IRedisProvider.KeyExists) => KeyExistsResults.Dequeue(),
                nameof(IRedisProvider.ZAddAsync) => RecordZAdd(),
                _ => throw new NotSupportedException(targetMethod?.Name)
            };

        private Task<long> RecordZAdd()
        {
            ZAddCount++;
            return Task.FromResult((long)64);
        }
    }

    private class DistributedLockerProxy : DispatchProxy
    {
        public bool LockSuccess { get; set; }
        public int LockCount { get; private set; }
        public int UnlockCount { get; private set; }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
            => targetMethod?.Name switch
            {
                nameof(IDistributedLocker.LockAsync) => AcquireLock(),
                nameof(IDistributedLocker.SafedUnLockAsync) => ReleaseLock(),
                _ => throw new NotSupportedException(targetMethod?.Name)
            };

        private Task<(bool Success, string LockValue)> AcquireLock()
        {
            LockCount++;
            return Task.FromResult((LockSuccess, "lock-value"));
        }

        private Task<bool> ReleaseLock()
        {
            UnlockCount++;
            return Task.FromResult(true);
        }
    }
}
