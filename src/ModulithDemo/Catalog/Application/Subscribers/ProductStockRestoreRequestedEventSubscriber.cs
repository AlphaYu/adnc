namespace Adnc.Modulith.Catalog.Application.Subscribers;

public sealed class ProductStockRestoreRequestedEventSubscriber(
    IMessageTracker<EventTracker> tracker,
    IUnitOfWork unitOfWork,
    IEfRepository<Product> productRepo,
    IEventPublisher eventPublisher,
    ILogger<ProductStockRestoreRequestedEventSubscriber> logger) : ICapSubscribe
{
    private const string TrackerName = "modulith.catalog.stock-restore-requested.v1";

    [CapSubscribe(nameof(ProductStockRestoreRequestedEvent), Group = GroupConsts.Default)]
    public async Task HandleAsync(ProductStockRestoreRequestedEvent eventDto)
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

            var product = await productRepo.FetchAsync(x => x.Id == eventDto.ProductId, noTracking: false);
            if (product is null)
            {
                throw new InvalidOperationException($"The product {eventDto.ProductId} does not exist.");
            }

            product.Stock += eventDto.Quantity;
            await productRepo.UpdateAsync(product);

            var restoredEvent = new ProductStockRestoredEvent
            {
                Id = IdGenerater.GetNextId(),
                EventSource = nameof(HandleAsync),
                OrderId = eventDto.OrderId,
                ProductId = product.Id,
                Quantity = eventDto.Quantity
            };
            await eventPublisher.PublishAsync(restoredEvent);

            logger.LogInformation("Restored product {ProductId} stock for order {OrderId}.", product.Id, eventDto.OrderId);
            await unitOfWork.CommitAsync();
        }
        catch (Exception ex)
        {
            await unitOfWork.RollbackAsync();
            throw new InvalidOperationException($"{TrackerName}-{eventDto.Id}", ex);
        }
    }
}
