namespace Adnc.Modulith.Ordering.Application;

internal sealed class AppRegistrar(IServiceCollection services, IServiceInfo serviceInfo, IConfiguration configuration, ServiceLifetime lifetime = ServiceLifetime.Scoped)
    : AbstractAppRegistrar(services, serviceInfo, configuration, lifetime)
{
    protected override Assembly ApplicationLayerAssembly => Assembly.GetExecutingAssembly();

    protected override Assembly RepositoryOrDomainLayerAssembly => typeof(EntityInfo).Assembly;

    public override void AddApplication()
    {
        AddApplModulithDefault();
        AddCapEventBus(DbTypes.MYSQL,
        [
            typeof(Subscribers.CustomerBalanceDebitedEventSubscriber),
            typeof(Subscribers.CustomerBalanceDebitFailedEventSubscriber),
            typeof(Subscribers.CustomerBalanceRefundedEventSubscriber),
            typeof(Subscribers.ProductStockDeductedEventSubscriber),
            typeof(Subscribers.ProductStockDeductFailedEventSubscriber),
            typeof(Subscribers.ProductStockRestoredEventSubscriber)
        ]);
    }
}
