using Adnc.Infra.Core.Guard;
using Adnc.Infra.Redis.Caching.Configurations;
using Adnc.Infra.Redis.Caching.Core;
using Adnc.Infra.Redis.Core.Serialization;
using Adnc.Infra.Redis.Providers.StackExchange;

namespace Adnc.Infra.Redis.Caching.Provider;

/// <summary>
/// Default redis caching provider.
/// </summary>
public partial class DefaultCachingProvider : AbstracCacheProvider, ICacheProvider
{
    /// <summary>
    /// The cache options.
    /// </summary>
    private readonly IOptions<CacheOptions> _cacheOptions;

    /// <summary>
    /// The cache stats.
    /// </summary>
    private readonly CacheStats _cacheStats;

    /// <summary>
    /// The db provider.
    /// </summary>
    private readonly DefaultDatabaseProvider _dbProvider;

    /// <summary>
    /// The logger.
    /// </summary>
    private readonly ILogger? _logger;

    /// <summary>
    /// The cache.
    /// </summary>
    private readonly IDatabase _redisDb;

    /// <summary>
    /// The redis options.
    /// </summary>
    private readonly IOptions<RedisOptions> _redisOptions;

    /// <summary>
    /// The serializer.
    /// </summary>
    private readonly ISerializer _serializer;

    /// <summary>
    /// The servers.
    /// </summary>
    private readonly IEnumerable<IServer> _servers;

    /// <summary>
    /// Initializes a new instance of the <see cref="DefaultCachingProvider"/> class.
    /// </summary>
    /// <param name="dbProviders"></param>
    /// <param name="serializer"></param>
    /// <param name="redisOptions"></param>
    /// <param name="cacheOptions"></param>
    /// <param name="loggerFactory"></param>
    public DefaultCachingProvider(
        DefaultDatabaseProvider dbProviders,
        ISerializer serializer,
        IOptions<RedisOptions> redisOptions,
        IOptions<CacheOptions> cacheOptions,
        ILoggerFactory? loggerFactory = null)
    {
        ArgumentNullException.ThrowIfNull(dbProviders, nameof(dbProviders));

        _dbProvider = dbProviders;
        _serializer = serializer;
        _redisOptions = redisOptions;
        _cacheOptions = cacheOptions;
        _logger = loggerFactory?.CreateLogger<DefaultCachingProvider>();
        _redisDb = _dbProvider.GetDatabase();
        _servers = _dbProvider.GetServerList();
        _cacheStats = new CacheStats();
    }

    public override string CachingProviderType => Name + "." + nameof(DefaultCachingProvider);

    public override IOptions<CacheOptions> CacheOptions => _cacheOptions;

    public override string Name => CachingConstValue.Provider.StackExchange;

    /// <summary>
    /// The serializer.
    /// </summary>
    public override ISerializer Serializer => _serializer;

    /// <summary>
    /// Get the specified cacheKey, dataRetriever and expiration.
    /// </summary>
    /// <returns>The get.</returns>
    /// <param name="cacheKey">Cache key.</param>
    /// <param name="dataRetriever">Data retriever.</param>
    /// <param name="expiration">Expiration.</param>
    /// <typeparam name="T">The 1st type parameter.</typeparam>
    protected override CacheValue<T> BaseGet<T>(string cacheKey, Func<T> dataRetriever, TimeSpan expiration)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));
        Checker.Argument.ThrowIfLEZero(expiration, nameof(expiration));

        var bloomFilterName = GetPenetrationBloomFilterName();
        if (bloomFilterName is not null)
        {
            var exists = (bool)_redisDb.Execute("BF.EXISTS", bloomFilterName, cacheKey);
            if (!exists)
            {
                if (_cacheOptions.Value.EnableLogging)
                {
                    _logger?.LogInformation("Cache Penetrated : cachekey = {cacheKey}", cacheKey);
                }

                return CacheValue<T>.NoValue;
            }
        }

        var result = _redisDb.StringGet(cacheKey);
        if (!result.IsNull)
        {
            _cacheStats.OnHit();

            if (_cacheOptions.Value.EnableLogging)
            {
                _logger?.LogInformation("Cache Hit : cachekey = {cacheKey}", cacheKey);
            }

            var value = _serializer.Deserialize<T>(GetBytes(result));
            return new CacheValue<T>(value, true);
        }

        _cacheStats.OnMiss();

        if (_cacheOptions.Value.EnableLogging)
        {
            _logger?.LogInformation("Cache Missed : cachekey = {cacheKey}", cacheKey);
        }

        var lockWaitTimeoutMs = Math.Max(1, _cacheOptions.Value.LockWaitTimeoutMs);
        var lockWaitStarted = Environment.TickCount64;
        while (true)
        {
            var (success, lockValue) = _redisDb.Lock(cacheKey, Math.Max(1, _cacheOptions.Value.LockMs / 1000));
            if (success)
            {
                try
                {
                    var item = dataRetriever();
                    if (item != null)
                    {
                        Set(cacheKey, item, expiration);
                        return new CacheValue<T>(item, true);
                    }

                    return CacheValue<T>.NoValue;
                }
                finally
                {
                    _redisDb.SafedUnLock(cacheKey, lockValue);
                }
            }

            var cachedValue = BaseGet<T>(cacheKey);
            if (cachedValue.HasValue)
            {
                return cachedValue;
            }

            if (Environment.TickCount64 - lockWaitStarted >= lockWaitTimeoutMs)
            {
                throw new TimeoutException($"Timed out waiting for cache lock '{cacheKey}'.");
            }

            Thread.Sleep(_cacheOptions.Value.SleepMs);
        }
    }

    /// <summary>
    /// Get the specified cacheKey.
    /// </summary>
    /// <returns>The get.</returns>
    /// <param name="cacheKey">Cache key.</param>
    /// <typeparam name="T">The 1st type parameter.</typeparam>
    protected override CacheValue<T> BaseGet<T>(string cacheKey)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));

        var bloomFilterName = GetPenetrationBloomFilterName();
        if (bloomFilterName is not null)
        {
            var exists = (bool)_redisDb.Execute("BF.EXISTS", bloomFilterName, cacheKey);
            if (!exists)
            {
                if (_cacheOptions.Value.EnableLogging)
                {
                    _logger?.LogInformation("Cache Penetrated : cachekey = {cacheKey}", cacheKey);
                }

                return CacheValue<T>.NoValue;
            }
        }

        var result = _redisDb.StringGet(cacheKey);
        if (!result.IsNull)
        {
            _cacheStats.OnHit();

            if (_cacheOptions.Value.EnableLogging)
            {
                _logger?.LogInformation("Cache Hit : cachekey = {cacheKey}", cacheKey);
            }

            var value = _serializer.Deserialize<T>(GetBytes(result));
            return new CacheValue<T>(value, true);
        }
        else
        {
            _cacheStats.OnMiss();

            if (_cacheOptions.Value.EnableLogging)
            {
                _logger?.LogInformation("Cache Missed : cachekey = {cacheKey}", cacheKey);
            }

            return CacheValue<T>.NoValue;
        }
    }

    protected override CacheValue<object?> BaseGet(string cacheKey, Type type)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));
        ArgumentNullException.ThrowIfNull(type, nameof(type));

        var bloomFilterName = GetPenetrationBloomFilterName();
        if (bloomFilterName is not null)
        {
            var exists = (bool)_redisDb.Execute("BF.EXISTS", bloomFilterName, cacheKey);
            if (!exists)
            {
                if (_cacheOptions.Value.EnableLogging)
                {
                    _logger?.LogInformation("Cache Penetrated : cachekey = {cacheKey}", cacheKey);
                }

                return CacheValue<object?>.NoValue;
            }
        }

        var result = _redisDb.StringGet(cacheKey);
        if (!result.IsNull)
        {
            _cacheStats.OnHit();

            if (_cacheOptions.Value.EnableLogging)
            {
                _logger?.LogInformation("Cache Hit : cachekey = {cacheKey}", cacheKey);
            }

            return new CacheValue<object?>(_serializer.Deserialize(GetBytes(result), type), true);
        }

        _cacheStats.OnMiss();

        if (_cacheOptions.Value.EnableLogging)
        {
            _logger?.LogInformation("Cache Missed : cachekey = {cacheKey}", cacheKey);
        }

        return CacheValue<object?>.NoValue;
    }

    /// <summary>
    /// Remove the specified cacheKey.
    /// </summary>
    /// <returns>The remove.</returns>
    /// <param name="cacheKey">Cache key.</param>
    protected override void BaseRemove(string cacheKey)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));

        _redisDb.KeyDelete(cacheKey);
    }

    /// <summary>
    /// Set the specified cacheKey, cacheValue and expiration.
    /// </summary>
    /// <returns>The set.</returns>
    /// <param name="cacheKey">Cache key.</param>
    /// <param name="cacheValue">Cache value.</param>
    /// <param name="expiration">Expiration.</param>
    /// <typeparam name="T">The 1st type parameter.</typeparam>
    protected override void BaseSet<T>(string cacheKey, T cacheValue, TimeSpan expiration)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));
        ArgumentNullException.ThrowIfNull(cacheValue, nameof(cacheValue));
        Checker.Argument.ThrowIfLEZero(expiration, nameof(expiration));

        if (_cacheOptions.Value.MaxRdSecond > 0)
        {
            var addSec = new Random().Next(1, _cacheOptions.Value.MaxRdSecond);
            expiration = expiration.Add(TimeSpan.FromSeconds(addSec));
        }

        _redisDb.StringSet(
            cacheKey,
            _serializer.Serialize(cacheValue),
            expiration);
    }

    /// <summary>
    /// Exists the specified cacheKey.
    /// </summary>
    /// <returns>The exists.</returns>
    /// <param name="cacheKey">Cache key.</param>
    protected override bool BaseExists(string cacheKey)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));

        return _redisDb.KeyExists(cacheKey);
    }

    /// <summary>
    /// Removes cached item by cachekey's prefix.
    /// </summary>
    /// <param name="prefix">Prefix of CacheKey.</param>
    protected override void BaseRemoveByPrefix(string prefix)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(prefix, nameof(prefix));

        prefix = HandlePrefix(prefix);

        if (_cacheOptions.Value.EnableLogging)
        {
            _logger?.LogInformation("RemoveByPrefix : prefix = {prefix}", prefix);
        }

        var redisKeys = SearchRedisKeys(prefix);

        _redisDb.KeyDelete(redisKeys);
    }

    /// <summary>
    /// Searchs the redis keys.
    /// </summary>
    /// <returns>The redis keys.</returns>
    /// <remarks>
    /// If your Redis Servers support command SCAN ,
    /// IServer.Keys will use command SCAN to find out the keys.
    /// Following
    /// https://github.com/StackExchange/StackExchange.Redis/blob/master/StackExchange.Redis/StackExchange/Redis/RedisServer.cs#L289
    /// </remarks>
    /// <param name="pattern">Pattern.</param>
    private RedisKey[] SearchRedisKeys(string pattern)
    {
        var keys = new List<RedisKey>();

        foreach (var server in _servers)
        {
            // the default pageSize is 10, if there are too many keys here, it will hurt performance
            // see https://github.com/dotnetcore/Adnc.Infra.Redis/pull/199 for more information
            // from this redis dev specification, https://yq.aliyun.com/articles/531067 , maybe the appropriate scope is 100~500, using 200 here.
            keys.AddRange(server.Keys(pattern: pattern, database: _redisDb.Database, pageSize: 200));
        }

        return keys.Distinct().ToArray();

        //var keys = new HashSet<RedisKey>();

        //int nextCursor = 0;
        //do
        //{
        //    RedisResult redisResult = _cache.Execute("SCAN", nextCursor.ToString(), "MATCH", pattern, "COUNT", "1000");
        //    var innerResult = (RedisResult[])redisResult;

        //    nextCursor = int.Parse((string)innerResult[0]);

        //    List<RedisKey> resultLines = ((RedisKey[])innerResult[1]).ToList();

        //    keys.UnionWith(resultLines);
        //}
        //while (nextCursor != 0);

        //return keys.ToArray();
    }

    /// <summary>
    /// Handles the prefix of CacheKey.
    /// </summary>
    /// <param name="prefix">Prefix of CacheKey.</param>
    /// <exception cref="ArgumentException"></exception>
    private static string HandlePrefix(string prefix)
    {
        // Don't start with *
#pragma warning disable SYSLIB1045 // “GeneratedRegexAttribute”。
        prefix = new System.Text.RegularExpressions.Regex("^\\*+").Replace(prefix, "");
#pragma warning restore SYSLIB1045 // “GeneratedRegexAttribute”。

        if (prefix.Length == 0)
        {
            throw new ArgumentException("The prefix must contain a character other than '*'.", nameof(prefix));
        }

        // End with *
        if (!prefix.EndsWith("*", StringComparison.OrdinalIgnoreCase))
        {
            prefix = string.Concat(prefix, "*");
        }

        return prefix;
    }

    /// <summary>
    /// Sets all.
    /// </summary>
    /// <param name="values">Values.</param>
    /// <param name="expiration">Expiration.</param>
    /// <typeparam name="T">The 1st type parameter.</typeparam>
    protected override void BaseSetAll<T>(IDictionary<string, T> values, TimeSpan expiration)
    {
        Checker.Argument.ThrowIfLEZero(expiration, nameof(expiration));
        Checker.Argument.ThrowIfNullOrCountLEZero(values, nameof(values));

        foreach (var item in values)
        {
            _redisDb.StringSet(item.Key, _serializer.Serialize(item.Value), expiration);
        }
    }

    /// <summary>
    /// Gets all.
    /// </summary>
    /// <returns>The all.</returns>
    /// <param name="cacheKeys">Cache keys.</param>
    /// <typeparam name="T">The 1st type parameter.</typeparam>
    protected override IDictionary<string, CacheValue<T>> BaseGetAll<T>(IEnumerable<string> cacheKeys)
    {
        Checker.Argument.ThrowIfNullOrCountLEZero(cacheKeys, nameof(cacheKeys));

        var keyArray = cacheKeys.ToArray();
        var values = _redisDb.StringGet(keyArray.Select(k => (RedisKey)k).ToArray());

        var result = new Dictionary<string, CacheValue<T>>();
        for (var i = 0; i < keyArray.Length; i++)
        {
            var cachedValue = values[i];
            if (!cachedValue.IsNull)
            {
                result.Add(keyArray[i], new CacheValue<T>(_serializer.Deserialize<T>(GetBytes(cachedValue)), true));
            }
            else
            {
                result.Add(keyArray[i], CacheValue<T>.NoValue);
            }
        }

        return result;
    }

    /// <summary>
    /// Gets the by prefix.
    /// </summary>
    /// <returns>The by prefix.</returns>
    /// <param name="prefix">Prefix.</param>
    /// <typeparam name="T">The 1st type parameter.</typeparam>
    protected override IDictionary<string, CacheValue<T>> BaseGetByPrefix<T>(string prefix)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(prefix, nameof(prefix));

        prefix = HandlePrefix(prefix);

        var redisKeys = SearchRedisKeys(prefix);

        var values = _redisDb.StringGet(redisKeys).ToArray();

        var result = new Dictionary<string, CacheValue<T>>();
        for (var i = 0; i < redisKeys.Length; i++)
        {
            var key = (string?)redisKeys[i] ?? throw new InvalidOperationException("Redis returned a null key.");
            var cachedValue = values[i];
            if (!cachedValue.IsNull)
            {
                result.Add(key, new CacheValue<T>(_serializer.Deserialize<T>(GetBytes(cachedValue)), true));
            }
            else
            {
                result.Add(key, CacheValue<T>.NoValue);
            }
        }

        return result;
    }

    /// <summary>
    /// Removes all.
    /// </summary>
    /// <param name="cacheKeys">Cache keys.</param>
    protected override void BaseRemoveAll(IEnumerable<string> cacheKeys)
    {
        Checker.Argument.ThrowIfNullOrCountLEZero(cacheKeys, nameof(cacheKeys));

        var redisKeys = cacheKeys.Where(k => !string.IsNullOrEmpty(k)).Select(k => (RedisKey)k).ToArray();
        if (redisKeys.Length > 0)
        {
            _redisDb.KeyDelete(redisKeys);
        }
    }

    /// <summary>
    /// Gets the count.
    /// </summary>
    /// <returns>The count.</returns>
    /// <param name="prefix">Prefix.</param>
    protected override int BaseGetCount(string prefix = "")
    {
        if (string.IsNullOrWhiteSpace(prefix))
        {
            var allCount = 0;

            foreach (var server in _servers)
            {
                allCount += (int)server.DatabaseSize(_redisDb.Database);
            }

            return allCount;
        }

        return SearchRedisKeys(HandlePrefix(prefix)).Length;
    }

    /// <summary>
    /// Flush All Cached Item.
    /// </summary>
    protected override void BaseFlush()
    {
        if (_cacheOptions.Value.EnableLogging)
        {
            _logger?.LogInformation("Redis -- Flush");
        }

        foreach (var server in _servers)
        {
            server.FlushDatabase(_redisDb.Database);
        }
    }

    /// <summary>
    /// Tries the set.
    /// </summary>
    /// <returns><c>true</c>, if set was tryed, <c>false</c> otherwise.</returns>
    /// <param name="cacheKey">Cache key.</param>
    /// <param name="cacheValue">Cache value.</param>
    /// <param name="expiration">Expiration.</param>
    /// <typeparam name="T">The 1st type parameter.</typeparam>
    protected override bool BaseTrySet<T>(string cacheKey, T cacheValue, TimeSpan expiration)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));
        ArgumentNullException.ThrowIfNull(cacheValue, nameof(cacheValue));
        Checker.Argument.ThrowIfLEZero(expiration, nameof(expiration));

        if (_cacheOptions.Value.MaxRdSecond > 0)
        {
            var addSec = new Random().Next(1, _cacheOptions.Value.MaxRdSecond);
            expiration = expiration.Add(TimeSpan.FromSeconds(addSec));
        }

        return _redisDb.StringSet(
            cacheKey,
            _serializer.Serialize(cacheValue),
            expiration,
            When.NotExists
            );
    }

    /// <summary>
    /// Get the expiration of cache key
    /// </summary>
    /// <param name="cacheKey">cache key</param>
    /// <returns>expiration</returns>
    protected override TimeSpan BaseGetExpiration(string cacheKey)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));

        var timeSpan = _redisDb.KeyTimeToLive(cacheKey);
        return timeSpan is not null && timeSpan.HasValue ? timeSpan.Value : TimeSpan.Zero;
    }

    protected override void BaseKeyExpire(IEnumerable<string> cacheKeys, int seconds)
    {
        Checker.Argument.ThrowIfNullOrCountLEZero(cacheKeys, nameof(cacheKeys));

        _redisDb.KeyExpire(cacheKeys, seconds);
    }

    private string? GetPenetrationBloomFilterName()
    {
        if (!_redisOptions.Value.EnableBloomFilter)
        {
            return null;
        }

        var setting = _cacheOptions.Value.PenetrationSetting
            ?? throw new InvalidOperationException("PenetrationSetting must be configured when the Redis Bloom filter is enabled.");
        if (setting.Disable)
        {
            return null;
        }

        var name = setting.BloomFilterSetting?.Name;
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException("PenetrationSetting.BloomFilterSetting.Name must be configured when cache penetration protection is enabled.");
        }

        return name;
    }

    private static byte[] GetBytes(RedisValue value) =>
        (byte[]?)value ?? throw new InvalidOperationException("Redis returned a null value.");
}
