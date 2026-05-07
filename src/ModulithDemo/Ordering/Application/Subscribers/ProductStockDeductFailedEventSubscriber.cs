namespace Adnc.Modulith.Ordering.Application.Subscribers;

public sealed class ProductStockDeductFailedEventSubscriber(
    IMessageTracker<EventTracker> tracker,
    IUnitOfWork unitOfWork,
    IEfRepository<Order> orderRepo,
    IEventPublisher eventPublisher,
    ILogger<ProductStockDeductFailedEventSubscriber> logger)
    : AbstractEventSubscriber<ProductStockDeductFailedEvent, EventTracker>(tracker, unitOfWork), ICapSubscribe
{
    protected override string TrackerName => "modulith.ordering.product-stock-deduct-failed.v1";

    [CapSubscribe(nameof(ProductStockDeductFailedEvent), Group = GroupConsts.Default)]
    public override Task HandleAsync(ProductStockDeductFailedEvent eventDto)
        => ExecuteInTransactionAsync(eventDto);

    protected override async Task HandleCoreAsync(ProductStockDeductFailedEvent dto)
    {
        var order = await orderRepo.FetchAsync(x => x.Id == dto.OrderId, noTracking: false);
        if (order is null)
        {
            throw new InvalidOperationException($"The order {dto.OrderId} does not exist.");
        }

        order.CatalogFailed = true;
        if (order.CustomerConfirmed)
        {
            if (!order.CustomerCompensationRequested)
            {
                order.CustomerCompensationRequested = true;
                var refundRequestedEvent = new CustomerBalanceRefundRequestedEvent
                {
                    Id = IdGenerater.GetNextId(),
                    EventSource = nameof(HandleAsync),
                    OrderId = order.Id,
                    CustomerId = order.CustomerId,
                    Amount = order.TotalAmount
                };
                await eventPublisher.PublishAsync(refundRequestedEvent);
            }

            order.Status = "Compensating";
        }
        else
        {
            order.Status = "Failed";
        }

        await orderRepo.UpdateAsync(order);
        logger.LogInformation("Marked order {OrderId} as catalog deduction failed.", order.Id);
    }
}
