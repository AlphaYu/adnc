namespace Adnc.Modulith.Catalog.Application.Subscribers;

internal sealed class OrderSubmittedEventSubscriber(
    IMessageTracker<EventTracker> tracker,
    IUnitOfWork unitOfWork,
    IEfRepository<Product> productRepo,
    IEventPublisher eventPublisher,
    ILogger<OrderSubmittedEventSubscriber> logger)
    : AbstractEventSubscriber<OrderSubmittedEvent, EventTracker>(tracker, unitOfWork), ICapSubscribe
{
    protected override string TrackerName => "modulith.catalog.order-submitted.v1";

    [CapSubscribe(nameof(OrderSubmittedEvent), Group = GroupConsts.Default)]
    public override Task HandleAsync(OrderSubmittedEvent eventDto)
        => ExecuteInTransactionAsync(eventDto, distributed: true);

    protected override async Task HandleCoreAsync(OrderSubmittedEvent dto)
    {
        var product = await productRepo.FetchAsync(x => x.Id == dto.ProductId, noTracking: false);
        if (product is null)
        {
            var failedEvent = new ProductStockDeductFailedEvent
            {
                Id = IdGenerater.GetNextId(),
                EventSource = nameof(HandleAsync),
                OrderId = dto.OrderId,
                ProductId = dto.ProductId,
                Quantity = dto.Quantity,
                Reason = "ProductNotFound"
            };
            await eventPublisher.PublishAsync(failedEvent);
            return;
        }

        if (product.Stock < dto.Quantity)
        {
            var failedEvent = new ProductStockDeductFailedEvent
            {
                Id = IdGenerater.GetNextId(),
                EventSource = nameof(HandleAsync),
                OrderId = dto.OrderId,
                ProductId = product.Id,
                Quantity = dto.Quantity,
                Reason = "InsufficientStock"
            };
            await eventPublisher.PublishAsync(failedEvent);
            return;
        }

        product.Stock -= dto.Quantity;
        await productRepo.UpdateAsync(product);

        var confirmedEvent = new ProductStockDeductedEvent
        {
            Id = IdGenerater.GetNextId(),
            EventSource = nameof(HandleAsync),
            OrderId = dto.OrderId,
            ProductId = product.Id,
            Quantity = dto.Quantity
        };
        await eventPublisher.PublishAsync(confirmedEvent);

        logger.LogInformation("Deducted product {ProductId} stock for order {OrderId}.", product.Id, dto.OrderId);
    }
}
