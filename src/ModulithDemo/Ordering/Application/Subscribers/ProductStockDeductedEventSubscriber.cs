namespace Adnc.Modulith.Ordering.Application.Subscribers;

internal sealed class ProductStockDeductedEventSubscriber(
    IMessageTracker<EventTracker> tracker,
    IUnitOfWork unitOfWork,
    IEfRepository<Order> orderRepo,
    IEventPublisher eventPublisher,
    ILogger<ProductStockDeductedEventSubscriber> logger)
    : AbstractEventSubscriber<ProductStockDeductedEvent, EventTracker>(tracker, unitOfWork), ICapSubscribe
{
    protected override string TrackerName => "modulith.ordering.product-stock-deducted.v1";

    [CapSubscribe(nameof(ProductStockDeductedEvent), Group = GroupConsts.Default)]
    public override Task HandleAsync(ProductStockDeductedEvent eventDto)
        => ExecuteInTransactionAsync(eventDto);

    protected override async Task HandleCoreAsync(ProductStockDeductedEvent dto)
    {
        var order = await orderRepo.FetchAsync(x => x.Id == dto.OrderId, noTracking: false);
        if (order is null)
        {
            throw new InvalidOperationException($"The order {dto.OrderId} does not exist.");
        }

        order.CatalogConfirmed = true;
        order.LastEventId = dto.Id;
        order.LastEventName = nameof(ProductStockDeductedEvent);
        OrderSagaTraceHelper.Append(order, dto.Id, nameof(ProductStockDeductedEvent), "Confirmed");
        if (order.CustomerFailed)
            {
                if (!order.CatalogCompensationRequested)
                {
                order.CatalogCompensationRequested = true;
                order.CompensationTimeoutAt = DateTime.UtcNow.AddMinutes(30);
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
        }
        OrderStatusTransitions.ApplyCatalogConfirmed(order);
        await orderRepo.UpdateAsync(order);

        logger.LogInformation("Updated order {OrderId} after catalog stock confirmation.", order.Id);
    }
}
