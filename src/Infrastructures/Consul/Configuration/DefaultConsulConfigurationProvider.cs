namespace Adnc.Infra.Consul.Configuration;

public sealed class DefaultConsulConfigurationProvider(ConsulClient consulClient, string consulKeyPath, bool reloadOnChanges) : ConfigurationProvider
{
    private ulong _currentIndex;

    internal bool ReloadOnChanges => reloadOnChanges;
    internal string KeyPath => consulKeyPath;

    public override void Load()
    {
        LoadData(GetData().GetAwaiter().GetResult());
    }

    private void LoadData(QueryResult<KVPair> queryResult)
    {
        if (queryResult.Response == null
            || queryResult.Response.Value == null
            || queryResult.Response.Value.Length == 0)
        {
            Data = new Dictionary<string, string?>();
        }
        else
        {
            using Stream stream = new MemoryStream(queryResult.Response.Value);
            Data = JsonConfigurationFileParser.Parse(stream);
        }
        _currentIndex = queryResult.LastIndex;
    }

    private async Task<QueryResult<KVPair>> GetData()
    {
        var res = await consulClient.KV.Get(consulKeyPath);
        if (res.StatusCode == HttpStatusCode.OK || res.StatusCode == HttpStatusCode.NotFound)
        {
            return res;
        }
        throw new InvalidOperationException($"Error loading configuration from consul. Status code: {res.StatusCode}.");
    }

    internal async Task ReloadIfChangedAsync(CancellationToken cancellationToken)
    {
        var queryResult = await GetData(new QueryOptions
        {
            WaitIndex = _currentIndex,
            WaitTime = TimeSpan.FromMinutes(5)
        }, cancellationToken);
        if (queryResult.LastIndex != _currentIndex)
        {
            LoadData(queryResult);
            OnReload();
        }
    }

    private Task<QueryResult<KVPair>> GetData(
        QueryOptions? queryOptions = null,
        CancellationToken cancellationToken = default)
        => queryOptions is null
            ? consulClient.KV.Get(consulKeyPath, cancellationToken)
            : consulClient.KV.Get(consulKeyPath, queryOptions, cancellationToken);
}
