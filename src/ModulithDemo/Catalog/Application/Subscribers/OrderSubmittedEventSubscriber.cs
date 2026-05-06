namespace Adnc.Modulith.Catalog.Application.Subscribers;

public sealed class OrderSubmittedEventSubscriber(
    IMessageTracker<EventTracker> tracker,
    IUnitOfWork unitOfWork,
    IEfRepository<Product> productRepo,
    IEventPublisher eventPublisher,
    ILogger<OrderSubmittedEventSubscriber> logger) : ICapSubscribe
{
    private const string TrackerName = "modulith.catalog.order-submitted.v1";

    [CapSubscribe(nameof(OrderSubmittedEvent), Group = GroupConsts.Default)]
    public async Task HandleAsync(OrderSubmittedEvent eventDto)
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
                var failedEvent = new ProductStockDeductFailedEvent
                {
                    Id = IdGenerater.GetNextId(),
                    EventSource = nameof(HandleAsync),
                    OrderId = eventDto.OrderId,
                    ProductId = eventDto.ProductId,
                    Quantity = eventDto.Quantity,
                    Reason = "ProductNotFound"
                };
                await eventPublisher.PublishAsync(failedEvent);
                await unitOfWork.CommitAsync();
                return;
            }

            if (product.Stock < eventDto.Quantity)
            {
                var failedEvent = new ProductStockDeductFailedEvent
                {
                    Id = IdGenerater.GetNextId(),
                    EventSource = nameof(HandleAsync),
                    OrderId = eventDto.OrderId,
                    ProductId = product.Id,
                    Quantity = eventDto.Quantity,
                    Reason = "InsufficientStock"
                };
                await eventPublisher.PublishAsync(failedEvent);
                await unitOfWork.CommitAsync();
                return;
            }

            product.Stock -= eventDto.Quantity;
            await productRepo.UpdateAsync(product);

            var confirmedEvent = new ProductStockDeductedEvent
            {
                Id = IdGenerater.GetNextId(),
                EventSource = nameof(HandleAsync),
                OrderId = eventDto.OrderId,
                ProductId = product.Id,
                Quantity = eventDto.Quantity
            };
            await eventPublisher.PublishAsync(confirmedEvent);

            logger.LogInformation("Deducted product {ProductId} stock for order {OrderId}.", product.Id, eventDto.OrderId);
            await unitOfWork.CommitAsync();
        }
        catch (Exception ex)
        {
            await unitOfWork.RollbackAsync();
            throw new InvalidOperationException($"{TrackerName}-{eventDto.Id}", ex);
        }
    }
}
