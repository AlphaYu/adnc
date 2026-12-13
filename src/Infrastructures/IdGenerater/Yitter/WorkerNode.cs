namespace Adnc.Infra.IdGenerater.Yitter;

public sealed class WorkerNode
{
    private readonly IDistributedLocker _distributedLocker;
    private readonly ILogger<WorkerNode> _logger;
    private readonly string _name;
    private readonly string _redisKey;
    private readonly IRedisProvider _redisProvider;

    public WorkerNode(ILogger<WorkerNode> logger, IRedisProvider redisProvider, IDistributedLocker distributedLocker, string name)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(redisProvider);
        ArgumentNullException.ThrowIfNull(distributedLocker);
        _logger = logger;
        _redisProvider = redisProvider;
        _distributedLocker = distributedLocker;
        _name = ValidateName(name);
        _redisKey = $"adnc:{_name}:workids";
    }

    internal async Task InitWorkerNodesAsync(CancellationToken cancellationToken = default)
    {
        while (!_redisProvider.KeyExists(_redisKey))
        {
            cancellationToken.ThrowIfCancellationRequested();
            _logger.LogInformation("Starting InitWorkerNodes:{_redisKey}", _redisKey);

            var (success, lockValue) = await _distributedLocker.LockAsync(_redisKey);

            if (!success)
            {
                await Task.Delay(300, cancellationToken);
                continue;
            }

            long count = 0;
            try
            {
                if (_redisProvider.KeyExists(_redisKey))
                {
                    return;
                }

                var set = new Dictionary<long, double>();
                for (long index = 0; index <= IdGenerater.MaxWorkerId; index++)
                {
                    set.Add(index, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                }
                count = await _redisProvider.ZAddAsync(_redisKey, set);
            }
            finally
            {
                await _distributedLocker.SafedUnLockAsync(_redisKey, lockValue);
            }

            _logger.LogInformation("Finlished InitWorkerNodes:{_redisKey}:{count}", _redisKey, count);
            return;
        }

        _logger.LogInformation("Exists WorkerNodes:{_redisKey}", _redisKey);
    }

    internal async Task<long> GetWorkerIdAsync()
    {
        var scirpt = @"local workerids = redis.call('ZRANGE', @key, @start,@stop)
                                    redis.call('ZADD',@key,@score,workerids[1])
                                    return workerids[1]";

        var parameters = new { key = _redisKey, start = 0, stop = 0, score = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() };
        var luaResult = (byte[])await _redisProvider.ScriptEvaluateAsync(scirpt, parameters);
        var workerId = _redisProvider.Serializer.Deserialize<long>(luaResult);

        _logger.LogInformation("Get WorkerNodes:{workerId}", workerId);

        return workerId;
    }

    internal async Task RefreshWorkerIdScoreAsync(long workerId, double? workerIdScore = null)
    {
        if (workerId < 0 || workerId > IdGenerater.MaxWorkerId)
        {
            throw new InvalidDataException(string.Format("worker Id can't be greater than {0} or less than 0", IdGenerater.MaxWorkerId));
        }

        var score = workerIdScore ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        await _redisProvider.ZAddAsync(_redisKey, new Dictionary<long, double> { { workerId, score } });
        _logger.LogInformation("Refresh WorkerNodes:{workerId}:{score}", workerId, score);
    }

    public string GetWorkerNodeName() => _name;

    private static string ValidateName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return name;
    }
}
