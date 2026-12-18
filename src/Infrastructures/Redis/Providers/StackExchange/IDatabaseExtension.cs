using System.Diagnostics;
using Adnc.Infra.Redis.Core.Internal;

namespace StackExchange.Redis;

public static class DatabaseExtension
{
    #region Expire keys

    private const string KeyExpireScript = @"for i, inkey in ipairs(KEYS) do
                                       redis.call('EXPIRE',inkey,ARGV[1])
                                    end ";

    public static void KeyExpire(this IDatabase redisDb, IEnumerable<string> cacheKeys, int seconds)
    {
        Checker.Argument.ThrowIfNullOrCountLEZero(cacheKeys, nameof(cacheKeys));

        var keys = Array.ConvertAll(cacheKeys.ToArray(), item => (RedisKey)item);
        var values = new RedisValue[] { seconds };
        redisDb.ScriptEvaluate(KeyExpireScript, keys, values);
    }

    public static async Task KeyExpireAsync(this IDatabase redisDb, IEnumerable<string> cacheKeys, int seconds)
    {
        Checker.Argument.ThrowIfNullOrCountLEZero(cacheKeys, nameof(cacheKeys));

        var keys = Array.ConvertAll(cacheKeys.ToArray(), item => (RedisKey)item);
        var values = new RedisValue[] { seconds };
        await redisDb.ScriptEvaluateAsync(KeyExpireScript, keys, values);
    }

    #endregion Expire keys

    #region Distributed Locker

    public static (bool Success, string LockValue) Lock(this IDatabase redisDb, string cacheKey, int timeoutSeconds = 5, bool autoDelay = false)
        => Lock(redisDb, cacheKey, timeoutSeconds, autoDelay, null);

    internal static (bool Success, string LockValue) Lock(IDatabase redisDb, string cacheKey, int timeoutSeconds, bool autoDelay, ILogger? logger)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));
        Checker.Argument.ThrowIfLEZero(timeoutSeconds, nameof(timeoutSeconds));

        var lockKey = GetLockKey(cacheKey);
        var lockValue = Guid.NewGuid().ToString();
        var timeoutMilliseconds = (long)timeoutSeconds * 1000;
        var expiration = TimeSpan.FromMilliseconds(timeoutMilliseconds);
        var acquiredAt = Stopwatch.GetTimestamp();
        var flag = redisDb.StringSet(lockKey, lockValue, expiration, When.NotExists);
        if (flag && autoDelay)
        {
            var refreshInterval = TimeSpan.FromMilliseconds(Math.Min(timeoutMilliseconds / 3, uint.MaxValue - 1L));
            var renewal = new LockRenewal(redisDb, lockKey, lockValue, timeoutMilliseconds, acquiredAt, logger);
            var autoDelayTimer = new Timer(renewal.Delay, null, refreshInterval, refreshInterval);
            var addResult = AutoDelayTimers.Instance.TryAdd(lockValue, autoDelayTimer);
            if (!addResult)
            {
                autoDelayTimer?.Dispose();
                redisDb.SafedUnLock(cacheKey, lockValue);
                return (false, string.Empty);
            }
        }
        return (flag, flag ? lockValue : string.Empty);
    }

    public static Task<(bool Success, string LockValue)> LockAsync(this IDatabase redisDb, string cacheKey, int timeoutSeconds = 5, bool autoDelay = false)
        => LockAsync(redisDb, cacheKey, timeoutSeconds, autoDelay, null);

    internal static async Task<(bool Success, string LockValue)> LockAsync(IDatabase redisDb, string cacheKey, int timeoutSeconds, bool autoDelay, ILogger? logger)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));
        Checker.Argument.ThrowIfLEZero(timeoutSeconds, nameof(timeoutSeconds));

        var lockKey = GetLockKey(cacheKey);
        var lockValue = Guid.NewGuid().ToString();
        var timeoutMilliseconds = (long)timeoutSeconds * 1000;
        var expiration = TimeSpan.FromMilliseconds(timeoutMilliseconds);
        var acquiredAt = Stopwatch.GetTimestamp();
        var flag = await redisDb.StringSetAsync(lockKey, lockValue, expiration, When.NotExists);
        if (flag && autoDelay)
        {
            var refreshInterval = TimeSpan.FromMilliseconds(Math.Min(timeoutMilliseconds / 3, uint.MaxValue - 1L));
            var renewal = new LockRenewal(redisDb, lockKey, lockValue, timeoutMilliseconds, acquiredAt, logger);
            var autoDelayTimer = new Timer(renewal.Delay, null, refreshInterval, refreshInterval);
            var addResult = AutoDelayTimers.Instance.TryAdd(lockValue, autoDelayTimer);
            if (!addResult)
            {
                autoDelayTimer?.Dispose();
                await redisDb.SafedUnLockAsync(cacheKey, lockValue);
                return (false, string.Empty);
            }
        }
        return (flag, flag ? lockValue : string.Empty);
    }

    public static bool SafedUnLock(this IDatabase redisDb, string cacheKey, string lockValue)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));
        ArgumentNullException.ThrowIfNullOrWhiteSpace(lockValue, nameof(lockValue));

        var lockKey = GetLockKey(cacheKey);
        var script = @"local invalue = @value
                                    local currvalue = redis.call('get',@key)
                                    if(invalue==currvalue) then redis.call('del',@key)
                                        return 1
                                    else
                                        return 0
                                    end";
        var parameters = new { key = lockKey, value = lockValue };
        var prepared = LuaScript.Prepare(script);
        var result = (int)redisDb.ScriptEvaluate(prepared, parameters);
        if (result == 1)
        {
            AutoDelayTimers.Instance.CloseTimer(lockValue);
            return true;
        }
        return false;
    }

    public static async Task<bool> SafedUnLockAsync(this IDatabase redisDb, string cacheKey, string lockValue)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));
        ArgumentNullException.ThrowIfNullOrWhiteSpace(lockValue, nameof(lockValue));

        var lockKey = GetLockKey(cacheKey);
        var script = @"local invalue = @value
                                    local currvalue = redis.call('get',@key)
                                    if(invalue==currvalue) then redis.call('del',@key)
                                        return 1
                                    else
                                        return 0
                                    end";
        var parameters = new { key = lockKey, value = lockValue };
        var prepared = LuaScript.Prepare(script);
        var result = (int)await redisDb.ScriptEvaluateAsync(prepared, parameters);
        if (result == 1)
        {
            AutoDelayTimers.Instance.CloseTimer(lockValue);
            return true;
        }
        return false;
    }

    private sealed class LockRenewal(IDatabase redisDb, string key, string value, long milliseconds, long lastRenewal, ILogger? logger)
    {
        private long _lastRenewal = lastRenewal;
        private int _running;

        public void Delay(object? state) => _ = DelayAsync();

        private async Task DelayAsync()
        {
            if (Interlocked.Exchange(ref _running, 1) != 0)
            {
                return;
            }

            try
            {
                if (!AutoDelayTimers.Instance.ContainsKey(value))
                {
                    return;
                }

                if (Stopwatch.GetElapsedTime(_lastRenewal) >= TimeSpan.FromMilliseconds(milliseconds))
                {
                    AutoDelayTimers.Instance.CloseTimer(value);
                    LogFailure(null, "Distributed lock renewal stopped because its lease may have expired.");
                    return;
                }

                var startedAt = Stopwatch.GetTimestamp();
                var script = @"local val = redis.call('GET', @key)
                                    if val==@value then
                                        redis.call('PEXPIRE', @key, @milliseconds)
                                        return 1
                                    end
                                    return 0";
                object parameters = new { key, value, milliseconds };
                var prepared = LuaScript.Prepare(script);
                var result = await redisDb.ScriptEvaluateAsync(prepared, parameters, CommandFlags.None).ConfigureAwait(false);
                if ((int)result == 0)
                {
                    AutoDelayTimers.Instance.CloseTimer(value);
                    LogFailure(null, "Distributed lock renewal stopped because ownership was lost.");
                }
                else
                {
                    _lastRenewal = startedAt;
                }
            }
            catch (Exception ex)
            {
                LogFailure(ex, "Distributed lock renewal failed; ownership is uncertain.");
            }
            finally
            {
                Volatile.Write(ref _running, 0);
            }
        }

        private void LogFailure(Exception? exception, string message)
        {
            try
            {
                if (logger is not null)
                {
                    logger.LogWarning(exception, "{Message}", message);
                }
                else
                {
                    Trace.TraceWarning("{0} {1}", message, exception);
                }
            }
            catch (Exception)
            {
                // A failing logger must not terminate the timer thread.
            }
        }
    }

    internal static string GetLockKey(string cacheKey)
    {
        return $"adnc:locker:{cacheKey}";
    }

    #endregion Distributed Locker

    #region Bloom Filter

    public static async Task BfReserveAsync(this IDatabase redisDb, RedisKey key, double errorRate, int initialCapacity)
        => await redisDb.ExecuteAsync("BF.RESERVE", key, errorRate, initialCapacity);

    public static async Task<bool> BfAddAsync(this IDatabase redisDb, RedisKey key, RedisValue value)
        => (bool)await redisDb.ExecuteAsync("BF.ADD", key, value);

    public static async Task<bool[]> BfAddAsync(this IDatabase redisDb, RedisKey key, IEnumerable<RedisValue> values)
        => (bool[]?)await redisDb.ExecuteAsync("BF.MADD", values.Cast<object>().Prepend(key).ToArray())
           ?? throw new InvalidDataException("Redis Bloom Filter BF.MADD returned no result.");

    public static async Task<bool> BfExistsAsync(this IDatabase redisDb, RedisKey key, RedisValue value)
        => (bool)await redisDb.ExecuteAsync("BF.EXISTS", key, value);

    public static async Task<bool[]> BfExistsAsync(this IDatabase redisDb, RedisKey key, IEnumerable<RedisValue> values)
        => (bool[]?)await redisDb.ExecuteAsync("BF.MEXISTS", values.Cast<object>().Prepend(key).ToArray())
           ?? throw new InvalidDataException("Redis Bloom Filter BF.MEXISTS returned no result.");

    #endregion Bloom Filter

    #region TopK

    public static async Task TopKReserveAsync(this IDatabase db, RedisKey key, int topK, int width = 8, int depth = 7, double decay = 0.9)
        => await db.ExecuteAsync("TOPK.RESERVE", key, topK, width, depth, decay);

    public static async Task<RedisValue> TopKAddAsync(this IDatabase db, RedisKey key, RedisValue value)
        => (RedisValue)await db.ExecuteAsync("TOPK.ADD", key, value);

    public static async Task<RedisValue[]> TopKAddAsync(this IDatabase db, RedisKey key, IEnumerable<RedisValue> values)
        => (RedisValue[]?)await db.ExecuteAsync("TOPK.ADD", values.Cast<object>().Prepend(key).ToArray())
           ?? throw new InvalidDataException("Redis TopK TOPK.ADD returned no result.");

    public static async Task<RedisValue> TopKIncrementAsync(this IDatabase db, RedisKey key, RedisValue value, int increment)
        => (RedisValue)await db.ExecuteAsync("TOPK.INCRBY", key, value, increment);

    public static async Task<RedisValue[]> TopKIncrementAsync(this IDatabase db, RedisKey key, (RedisValue value, int increment)[] increments)
        => (RedisValue[]?)await db.ExecuteAsync("TOPK.INCRBY", increments.SelectMany(i => new object[] { i.value, i.increment }).Prepend(key).ToArray())
           ?? throw new InvalidDataException("Redis TopK TOPK.INCRBY returned no result.");

    public static async Task<RedisValue[]> TopKListAsync(this IDatabase db, RedisKey key)
        => (RedisValue[]?)await db.ExecuteAsync("TOPK.LIST", key)
           ?? throw new InvalidDataException("Redis TopK TOPK.LIST returned no result.");

    public static async Task<bool> TopKQueryAsync(this IDatabase db, RedisKey key, RedisValue value)
        => (bool)await db.ExecuteAsync("TOPK.QUERY", key, value);

    public static async Task<bool[]> TopKQueryAsync(this IDatabase db, RedisKey key, RedisValue[] values)
        => (bool[]?)await db.ExecuteAsync("TOPK.QUERY", values.Cast<object>().Prepend(key).ToArray())
           ?? throw new InvalidDataException("Redis TopK TOPK.QUERY returned no result.");

    public static async Task<int> TopKCountAsync(this IDatabase db, RedisKey key, RedisValue value)
        => (int)await db.ExecuteAsync("TOPK.COUNT", key, value);

    public static async Task<int[]> TopKCountAsync(this IDatabase db, RedisKey key, RedisValue[] values)
        => (int[]?)await db.ExecuteAsync("TOPK.COUNT", values.Cast<object>().Prepend(key).ToArray())
           ?? throw new InvalidDataException("Redis TopK TOPK.COUNT returned no result.");

    #endregion TopK
}
