namespace Adnc.Modulith.Customer.Application;

internal sealed class AppRegistrar(IServiceCollection services, IServiceInfo serviceInfo, IConfiguration configuration, ServiceLifetime lifetime = ServiceLifetime.Scoped)
    : AbstractAppRegistrar(services, serviceInfo, configuration, lifetime)
{
    protected override Assembly ApplicationLayerAssembly => Assembly.GetExecutingAssembly();

    protected override Assembly RepositoryOrDomainLayerAssembly => typeof(TransactionLog).Assembly;

    public override void AddApplication()
    {
        AddApplModulithDefault();
        AddCapEventBus(DbTypes.MYSQL, [typeof(Subscribers.OrderSubmittedEventSubscriber), typeof(Subscribers.CustomerBalanceRefundRequestedEventSubscriber)]);
    }
}
