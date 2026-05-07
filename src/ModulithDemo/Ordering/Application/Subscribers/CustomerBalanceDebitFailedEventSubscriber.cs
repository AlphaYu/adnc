namespace Adnc.Modulith.Ordering.Application.Subscribers;

public sealed class CustomerBalanceDebitFailedEventSubscriber(
    IMessageTracker<EventTracker> tracker,
    IUnitOfWork unitOfWork,
    IEfRepository<Order> orderRepo,
    IEventPublisher eventPublisher,
    ILogger<CustomerBalanceDebitFailedEventSubscriber> logger)
    : AbstractEventSubscriber<CustomerBalanceDebitFailedEvent, EventTracker>(tracker, unitOfWork), ICapSubscribe
{
    protected override string TrackerName => "modulith.ordering.customer-balance-debit-failed.v1";

    [CapSubscribe(nameof(CustomerBalanceDebitFailedEvent), Group = GroupConsts.Default)]
    public override Task HandleAsync(CustomerBalanceDebitFailedEvent eventDto)
        => ExecuteInTransactionAsync(eventDto);

    protected override async Task HandleCoreAsync(CustomerBalanceDebitFailedEvent dto)
    {
        var order = await orderRepo.FetchAsync(x => x.Id == dto.OrderId, noTracking: false);
        if (order is null)
        {
            throw new InvalidOperationException($"The order {dto.OrderId} does not exist.");
        }

        order.CustomerFailed = true;
        if (order.CatalogConfirmed)
        {
            if (!order.CatalogCompensationRequested)
            {
                order.CatalogCompensationRequested = true;
                var restoreRequestedEvent = new ProductStockRestoreRequestedEvent
                {
                    Id = IdGenerater.GetNextId(),
                    EventSource = nameof(HandleAsync),
                    OrderId = order.Id,
                    ProductId = order.ProductId,
                    Quantity = order.Quantity
                };
                await eventPublisher.PublishAsync(restoreRequestedEvent);
            }

            order.Status = "Compensating";
        }
        else
        {
            order.Status = "Failed";
        }

        await orderRepo.UpdateAsync(order);
        logger.LogInformation("Marked order {OrderId} as customer debit failed.", order.Id);
    }
}
