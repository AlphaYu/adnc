namespace Adnc.Infra.Consul.Discover;

public interface IDiscoverProvider
{
    Task<IList<string>> GetAllHealthServicesAsync(CancellationToken cancellationToken = default);

    Task<string> GetSingleHealthServiceAsync(CancellationToken cancellationToken = default);
}
