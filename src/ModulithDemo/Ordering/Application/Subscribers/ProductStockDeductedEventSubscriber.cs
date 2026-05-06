namespace Adnc.Modulith.Ordering.Application.Subscribers;

public sealed class ProductStockDeductedEventSubscriber(
    IMessageTracker<EventTracker> tracker,
    IUnitOfWork unitOfWork,
    IEfRepository<Order> orderRepo,
    IEventPublisher eventPublisher,
    ILogger<ProductStockDeductedEventSubscriber> logger) : ICapSubscribe
{
    private const string TrackerName = "modulith.ordering.product-stock-deducted.v1";

    [CapSubscribe(nameof(ProductStockDeductedEvent), Group = GroupConsts.Default)]
    public async Task HandleAsync(ProductStockDeductedEvent eventDto)
    {
        eventDto.EventTarget = TrackerName;

        try
        {
            unitOfWork.BeginTransaction();

            var acquired = await tracker.TryAcquireAsync(eventDto);
            if (!acquired)
            {
                await unitOfWork.RollbackAsync();
                return;
            }

            var order = await orderRepo.FetchAsync(x => x.Id == eventDto.OrderId, noTracking: false);
            if (order is null)
            {
                throw new InvalidOperationException($"The order {eventDto.OrderId} does not exist.");
            }

            order.CatalogConfirmed = true;
            if (order.CustomerFailed)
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
                order.Status = order.CustomerConfirmed ? "Completed" : "CatalogConfirmed";
            }
            await orderRepo.UpdateAsync(order);

            logger.LogInformation("Updated order {OrderId} after catalog stock confirmation.", order.Id);
            await unitOfWork.CommitAsync();
        }
        catch (Exception ex)
        {
            await unitOfWork.RollbackAsync();
            throw new InvalidOperationException($"{TrackerName}-{eventDto.Id}", ex);
        }
    }
}
