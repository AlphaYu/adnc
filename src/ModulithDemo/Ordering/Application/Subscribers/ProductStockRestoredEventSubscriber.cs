namespace Adnc.Modulith.Ordering.Application.Subscribers;

internal sealed class ProductStockRestoredEventSubscriber(
    IMessageTracker<EventTracker> tracker,
    IUnitOfWork unitOfWork,
    IEfRepository<Order> orderRepo,
    ILogger<ProductStockRestoredEventSubscriber> logger)
    : AbstractEventSubscriber<ProductStockRestoredEvent, EventTracker>(tracker, unitOfWork), ICapSubscribe
{
    protected override string TrackerName => "modulith.ordering.product-stock-restored.v1";

    [CapSubscribe(nameof(ProductStockRestoredEvent), Group = GroupConsts.Default)]
    public override Task HandleAsync(ProductStockRestoredEvent eventDto)
        => ExecuteInTransactionAsync(eventDto);

    protected override async Task HandleCoreAsync(ProductStockRestoredEvent dto)
    {
        var order = await orderRepo.FetchAsync(x => x.Id == dto.OrderId, noTracking: false);
        if (order is null)
        {
            throw new InvalidOperationException($"The order {dto.OrderId} does not exist.");
        }

        order.CatalogCompensated = true;
        order.LastEventId = dto.Id;
        order.LastEventName = nameof(ProductStockRestoredEvent);
        OrderSagaTraceHelper.Append(order, dto.Id, nameof(ProductStockRestoredEvent), "Compensated");
        await OrderCompensationHelper.UpdateFinalStatusAsync(order, orderRepo);

        logger.LogInformation("Marked order {OrderId} catalog compensation completed.", order.Id);
    }
}
