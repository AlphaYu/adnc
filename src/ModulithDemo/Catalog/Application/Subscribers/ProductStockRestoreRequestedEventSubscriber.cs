namespace Adnc.Modulith.Catalog.Application.Subscribers;

internal sealed class ProductStockRestoreRequestedEventSubscriber(
    IMessageTracker<EventTracker> tracker,
    IUnitOfWork unitOfWork,
    IEfRepository<Product> productRepo,
    IEfRepository<StockRestoreOperation> stockRestoreOperationRepo,
    IEventPublisher eventPublisher,
    ILogger<ProductStockRestoreRequestedEventSubscriber> logger)
    : AbstractEventSubscriber<ProductStockRestoreRequestedEvent, EventTracker>(tracker, unitOfWork), ICapSubscribe
{
    protected override string TrackerName => "modulith.catalog.stock-restore-requested.v1";

    [CapSubscribe(nameof(ProductStockRestoreRequestedEvent), Group = GroupConsts.Default)]
    public override Task HandleAsync(ProductStockRestoreRequestedEvent eventDto)
        => ExecuteInTransactionAsync(eventDto, distributed: true);

    protected override async Task HandleCoreAsync(ProductStockRestoreRequestedEvent dto)
    {
        var acquired = await stockRestoreOperationRepo.ExecuteSqlInterpolatedAsync(
            $"INSERT IGNORE INTO mod_catalog_stock_restore_operation (id, orderid) VALUES ({IdGenerater.GetNextId()}, {dto.OrderId})");
        if (acquired == 0)
        {
            return;
        }

        var product = await productRepo.FetchAsync(x => x.Id == dto.ProductId, noTracking: false);
        if (product is null)
        {
            throw new InvalidOperationException($"The product {dto.ProductId} does not exist.");
        }

        product.Stock += dto.Quantity;
        await productRepo.UpdateAsync(product);

        var restoredEvent = new ProductStockRestoredEvent
        {
            Id = IdGenerater.GetNextId(),
            EventSource = nameof(HandleAsync),
            OrderId = dto.OrderId,
            ProductId = product.Id,
            Quantity = dto.Quantity
        };
        await eventPublisher.PublishAsync(restoredEvent);

        logger.LogInformation("Restored product {ProductId} stock for order {OrderId}.", product.Id, dto.OrderId);
    }
}
