using StackExchange.Redis;

namespace Adnc.Infra.Redis.Providers.StackExchange;

/// <summary>
/// Default redis caching provider.
/// </summary>
public partial class DefaultRedisProvider : IRedisProvider
{
    public bool HMSet(string cacheKey, Dictionary<string, string> vals, TimeSpan? expiration = null)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));

        if (expiration.HasValue)
        {
            var list = new List<HashEntry>();

            foreach (var item in vals)
            {
                list.Add(new HashEntry(item.Key, item.Value));
            }

            _redisDb.HashSet(cacheKey, list.ToArray());

            var flag = _redisDb.KeyExpire(cacheKey, expiration);

            return flag;
        }
        else
        {
            var list = new List<HashEntry>();

            foreach (var item in vals)
            {
                list.Add(new HashEntry(item.Key, item.Value));
            }

            _redisDb.HashSet(cacheKey, list.ToArray());

            return true;
        }
    }

    public bool HSet(string cacheKey, string field, string cacheValue)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));
        ArgumentNullException.ThrowIfNullOrWhiteSpace(field, nameof(field));

        return _redisDb.HashSet(cacheKey, field, cacheValue);
    }

    public bool HExists(string cacheKey, string field)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));
        ArgumentNullException.ThrowIfNullOrWhiteSpace(field, nameof(field));

        return _redisDb.HashExists(cacheKey, field);
    }

    public long HDel(string cacheKey, IList<string>? fields = null)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));

        if (fields != null && fields.Any())
        {
            return _redisDb.HashDelete(cacheKey, fields.Select(x => (RedisValue)x).ToArray());
        }
        else
        {
            var flag = _redisDb.KeyDelete(cacheKey);
            return flag ? 1 : 0;
        }
    }

    public string? HGet(string cacheKey, string field)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));
        ArgumentNullException.ThrowIfNullOrWhiteSpace(field, nameof(field));

        var res = _redisDb.HashGet(cacheKey, field);
        return res;
    }

    public Dictionary<string, string> HGetAll(string cacheKey)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));

        var dict = new Dictionary<string, string>();

        var vals = _redisDb.HashGetAll(cacheKey);

        foreach (var item in vals)
        {
            var name = (string?)item.Name ?? throw new InvalidDataException("A Redis hash field was null.");
            var value = (string?)item.Value ?? throw new InvalidDataException("A Redis hash value was null.");
            if (!dict.ContainsKey(name))
            {
                dict.Add(name, value);
            }
        }

        return dict;
    }

    public long HIncrBy(string cacheKey, string field, long val = 1)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));
        ArgumentNullException.ThrowIfNullOrWhiteSpace(field, nameof(field));

        return _redisDb.HashIncrement(cacheKey, field, val);
    }

    public List<string> HKeys(string cacheKey)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));

        var keys = _redisDb.HashKeys(cacheKey);
        return keys.Select(x => x.ToString()).ToList();
    }

    public long HLen(string cacheKey)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));

        return _redisDb.HashLength(cacheKey);
    }

    public List<string> HVals(string cacheKey)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));

        return _redisDb.HashValues(cacheKey).Select(x => x.ToString()).ToList();
    }

    public Dictionary<string, string?> HMGet(string cacheKey, IList<string> fields)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));
        Checker.Argument.ThrowIfNullOrCountLEZero(fields, nameof(fields));

        var dict = new Dictionary<string, string?>();

        var list = _redisDb.HashGet(cacheKey, fields.Select(x => (RedisValue)x).ToArray());

        for (var i = 0; i < fields.Count; i++)
        {
            if (!dict.ContainsKey(fields[i]))
            {
                dict.Add(fields[i], list[i]);
            }
        }

        return dict;
    }

    public async Task<bool> HMSetAsync(string cacheKey, Dictionary<string, string> vals, TimeSpan? expiration = null)
    {
        if (expiration.HasValue)
        {
            var list = new List<HashEntry>();

            foreach (var item in vals)
            {
                list.Add(new HashEntry(item.Key, item.Value));
            }

            await _redisDb.HashSetAsync(cacheKey, list.ToArray());

            var flag = await _redisDb.KeyExpireAsync(cacheKey, expiration.Value);

            return flag;
        }
        else
        {
            var list = new List<HashEntry>();

            foreach (var item in vals)
            {
                list.Add(new HashEntry(item.Key, item.Value));
            }

            await _redisDb.HashSetAsync(cacheKey, list.ToArray());
            return true;
        }
    }

    public async Task<bool> HSetAsync(string cacheKey, string field, string cacheValue)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));
        ArgumentNullException.ThrowIfNullOrWhiteSpace(field, nameof(field));

        return await _redisDb.HashSetAsync(cacheKey, field, cacheValue);
    }

    public async Task<bool> HExistsAsync(string cacheKey, string field)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));
        ArgumentNullException.ThrowIfNullOrWhiteSpace(field, nameof(field));

        return await _redisDb.HashExistsAsync(cacheKey, field);
    }

    public async Task<long> HDelAsync(string cacheKey, IList<string>? fields)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));

        if (fields != null && fields.Any())
        {
            return await _redisDb.HashDeleteAsync(cacheKey, fields.Select(x => (RedisValue)x).ToArray());
        }
        else
        {
            var flag = await _redisDb.KeyDeleteAsync(cacheKey);
            return flag ? 1 : 0;
        }
    }

    public async Task<string?> HGetAsync(string cacheKey, string field)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));
        ArgumentNullException.ThrowIfNullOrWhiteSpace(field, nameof(field));

        var res = await _redisDb.HashGetAsync(cacheKey, field);
        return res;
    }

    public async Task<Dictionary<string, string>> HGetAllAsync(string cacheKey)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));

        var dict = new Dictionary<string, string>();

        var vals = await _redisDb.HashGetAllAsync(cacheKey);

        foreach (var item in vals)
        {
            var name = (string?)item.Name ?? throw new InvalidDataException("A Redis hash field was null.");
            var value = (string?)item.Value ?? throw new InvalidDataException("A Redis hash value was null.");
            if (!dict.ContainsKey(name))
            {
                dict.Add(name, value);
            }
        }

        return dict;
    }

    public async Task<long> HIncrByAsync(string cacheKey, string field, long val = 1)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));
        ArgumentNullException.ThrowIfNullOrWhiteSpace(field, nameof(field));

        return await _redisDb.HashIncrementAsync(cacheKey, field, val);
    }

    public async Task<List<string>> HKeysAsync(string cacheKey)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));

        var keys = await _redisDb.HashKeysAsync(cacheKey);
        return keys.Select(x => x.ToString()).ToList();
    }

    public async Task<long> HLenAsync(string cacheKey)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));

        return await _redisDb.HashLengthAsync(cacheKey);
    }

    public async Task<List<string>> HValsAsync(string cacheKey)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));

        return (await _redisDb.HashValuesAsync(cacheKey)).Select(x => x.ToString()).ToList();
    }

    public async Task<Dictionary<string, string?>> HMGetAsync(string cacheKey, IList<string> fields)
    {
        ArgumentNullException.ThrowIfNullOrWhiteSpace(cacheKey, nameof(cacheKey));
        Checker.Argument.ThrowIfNullOrCountLEZero(fields, nameof(fields));

        var dict = new Dictionary<string, string?>();

        var res = await _redisDb.HashGetAsync(cacheKey, fields.Select(x => (RedisValue)x).ToArray());

        for (var i = 0; i < fields.Count; i++)
        {
            if (!dict.ContainsKey(fields[i]))
            {
                dict.Add(fields[i], res[i]);
            }
        }

        return dict;
    }
}
