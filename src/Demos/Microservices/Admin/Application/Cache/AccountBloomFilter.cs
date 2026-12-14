namespace Adnc.Demo.Admin.Application.Cache;

/// <summary>
/// Provides the bloom filter used for account existence checks.
/// </summary>
public class AccountBloomFilter(Lazy<IRedisProvider> redisProvider, Lazy<IDistributedLocker> distributedLocker, Lazy<IServiceProvider> serviceProvider)
    : AbstractBloomFilter(redisProvider, distributedLocker)
{
    public override string Name => CacheConsts.BloomfilterOfAccountsKey;

    public override double ErrorRate => 0.001;

    public override int Capacity => 10000000;

    /// <summary>
    /// Initializes the account bloom filter from persisted user accounts.
    /// </summary>
    public override async Task InitAsync()
    {
        var exists = await ExistsBloomFilterAsync();
        if (!exists)
        {
            using var scope = serviceProvider.Value.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IEfRepository<User>>();
            var values = await repository.GetQueryable()
                                         .Select(x => x.Account)
                                         .ToListAsync();
            await InitAsync(values);
        }
    }
}
