namespace Adnc.Modulith.Ordering.Application.Subscribers;

public sealed class ProductStockRestoredEventSubscriber(
    IMessageTracker<EventTracker> tracker,
    IUnitOfWork unitOfWork,
    IEfRepository<Order> orderRepo,
    ILogger<ProductStockRestoredEventSubscriber> logger) : ICapSubscribe
{
    private const string TrackerName = "modulith.ordering.product-stock-restored.v1";

    [CapSubscribe(nameof(ProductStockRestoredEvent), Group = GroupConsts.Default)]
    public async Task HandleAsync(ProductStockRestoredEvent eventDto)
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

            order.CatalogCompensated = true;
            await OrderCompensationHelper.UpdateFinalStatusAsync(order, orderRepo);

            logger.LogInformation("Marked order {OrderId} catalog compensation completed.", order.Id);
            await unitOfWork.CommitAsync();
        }
        catch (Exception ex)
        {
            await unitOfWork.RollbackAsync();
            throw new InvalidOperationException($"{TrackerName}-{eventDto.Id}", ex);
        }
    }
}
