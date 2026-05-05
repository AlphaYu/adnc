using Adnc.Infra.Repository.Dapper;
using Adnc.Infra.Repository.Dapper.Internal;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

sealed file class DapperModuleMarker;

public static class ServiceCollectionExtension
{
    public static IServiceCollection AddDapperModule(this IServiceCollection services, ServiceLifetime lifetime = ServiceLifetime.Scoped)
    {
        ArgumentNullException.ThrowIfNull(services, nameof(services));

        if (services.HasRegistrationMarker<DapperModuleMarker>())
        {
            return services;
        }

        services.AddRegistrationMarker<DapperModuleMarker>();

        services.Add(new ServiceDescriptor(typeof(IAdoExecuterWithQuerierRepository), typeof(DapperRepository), lifetime));
        services.Add(new ServiceDescriptor(typeof(IAdoExecuterRepository), typeof(DapperRepository), lifetime));
        services.Add(new ServiceDescriptor(typeof(IAdoQuerierRepository), typeof(DapperRepository), lifetime));
        SqlMapper.AddTypeHandler(new TimeStampeHandler());
        //services.TryAddScoped<IAdoExecuterRepository>(provider => provider.GetRequiredService<IAdoExecuterWithQuerierRepository>());
        //services.TryAddScoped<IAdoQuerierRepository>(provider => provider.GetRequiredService<IAdoExecuterWithQuerierRepository>());
        return services;
    }
}
