using System.Reflection;
using System.Runtime.CompilerServices;
using Adnc.Infra.Redis.Caching.Provider;
using Adnc.Infra.Redis.Core.Serialization;
using StackExchange.Redis;

namespace Adnc.Infra.Redis.Caching.IntegrationTests;

public sealed class CacheSetAllSyncTests
{
    [Fact]
    public async Task SetAll_waits_for_each_write_to_finish()
    {
        var (cache, database) = CreateProvider();
        database.BlockWrites = true;
        var operation = Task.Run(() => cache.SetAll(new Dictionary<string, int> { ["first"] = 1, ["second"] = 2 }, TimeSpan.FromMinutes(1)));
        try
        {
            await database.WriteStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.False(operation.IsCompleted);
        }
        finally
        {
            database.ReleaseWrites.Set();
        }

        await operation.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(2, database.Writes);
    }

    [Fact]
    public void SetAll_propagates_write_failure()
    {
        var (cache, database) = CreateProvider();
        database.FailWrites = true;

        var error = Assert.Throws<InvalidOperationException>(() =>
            cache.SetAll(new Dictionary<string, int> { ["first"] = 1 }, TimeSpan.FromMinutes(1)));

        Assert.Equal("write error", error.Message);
        Assert.Equal(1, database.Writes);
    }

    private static (DefaultCachingProvider Provider, DatabaseStub Database) CreateProvider()
    {
        var database = DispatchProxy.Create<IDatabase, DatabaseStub>();
        var serializer = DispatchProxy.Create<ISerializer, SerializerStub>();
        var provider = (DefaultCachingProvider)RuntimeHelpers.GetUninitializedObject(typeof(DefaultCachingProvider));
        typeof(DefaultCachingProvider).GetField("_redisDb", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(provider, database);
        typeof(DefaultCachingProvider).GetField("_serializer", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(provider, serializer);
        return (provider, (DatabaseStub)database);
    }

    public class DatabaseStub : DispatchProxy
    {
        public bool BlockWrites { get; set; }
        public bool FailWrites { get; set; }
        public int Writes { get; private set; }
        public TaskCompletionSource WriteStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public ManualResetEventSlim ReleaseWrites { get; } = new();

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name != nameof(IDatabase.StringSet))
            {
                throw new InvalidOperationException($"Unexpected Redis command: {targetMethod?.Name}");
            }

            Writes++;
            WriteStarted.TrySetResult();
            if (BlockWrites)
            {
                ReleaseWrites.Wait();
            }
            if (FailWrites)
            {
                throw new InvalidOperationException("write error");
            }
            return true;
        }
    }

    public class SerializerStub : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name == nameof(ISerializer.Serialize))
            {
                return new byte[] { 1 };
            }
            throw new NotSupportedException(targetMethod?.Name);
        }
    }
}
