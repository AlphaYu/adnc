namespace Adnc.Modulith.Ordering.Application.Subscribers;

public sealed class ProductStockDeductFailedEventSubscriber(
    IMessageTracker<EventTracker> tracker,
    IUnitOfWork unitOfWork,
    IEfRepository<Order> orderRepo,
    IEventPublisher eventPublisher,
    ILogger<ProductStockDeductFailedEventSubscriber> logger) : ICapSubscribe
{
    private const string TrackerName = "modulith.ordering.product-stock-deduct-failed.v1";

    [CapSubscribe(nameof(ProductStockDeductFailedEvent), Group = GroupConsts.Default)]
    public async Task HandleAsync(ProductStockDeductFailedEvent eventDto)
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
                order.Status = order.CustomerFailed ? "Failed" : "Failed";
            }

            await orderRepo.UpdateAsync(order);
            logger.LogInformation("Marked order {OrderId} as catalog deduction failed.", order.Id);
            await unitOfWork.CommitAsync();
        }
        catch (Exception ex)
        {
            await unitOfWork.RollbackAsync();
            throw new InvalidOperationException($"{TrackerName}-{eventDto.Id}", ex);
        }
    }
}
