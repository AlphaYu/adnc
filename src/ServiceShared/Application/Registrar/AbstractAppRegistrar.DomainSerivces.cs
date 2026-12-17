using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Adnc.Shared.Application.Registrar;

public abstract partial class AbstractAppRegistrar
{
    /// <summary>
    /// Registers domain services.
    /// </summary>
    protected virtual void AddDomainSerivces<TDomainService>(Action<IServiceCollection>? action = null)
        where TDomainService : class
    {
        ArgumentNullException.ThrowIfNull(DomainLayerAssembly, nameof(DomainLayerAssembly));

        var serviceType = typeof(TDomainService);
        var implTypes = DomainLayerAssembly.GetTypes().Where(type => type.IsAssignableTo(serviceType) && type.IsNotAbstractClass(false)).ToList();
        implTypes?.ForEach(implType =>
        {
            Services.TryAdd(new ServiceDescriptor(implType, implType, Lifetime));
        });
        action?.Invoke(Services);
    }
}
