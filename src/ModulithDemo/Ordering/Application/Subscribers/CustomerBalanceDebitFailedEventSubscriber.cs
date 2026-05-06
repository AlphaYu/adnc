namespace Adnc.Modulith.Ordering.Application.Subscribers;

public sealed class CustomerBalanceDebitFailedEventSubscriber(
    IMessageTracker<EventTracker> tracker,
    IUnitOfWork unitOfWork,
    IEfRepository<Order> orderRepo,
    IEventPublisher eventPublisher,
    ILogger<CustomerBalanceDebitFailedEventSubscriber> logger) : ICapSubscribe
{
    private const string TrackerName = "modulith.ordering.customer-balance-debit-failed.v1";

    [CapSubscribe(nameof(CustomerBalanceDebitFailedEvent), Group = GroupConsts.Default)]
    public async Task HandleAsync(CustomerBalanceDebitFailedEvent eventDto)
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

            order.CustomerFailed = true;
            if (order.CatalogConfirmed)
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
                order.Status = order.CatalogFailed ? "Failed" : "Failed";
            }

            await orderRepo.UpdateAsync(order);
            logger.LogInformation("Marked order {OrderId} as customer debit failed.", order.Id);
            await unitOfWork.CommitAsync();
        }
        catch (Exception ex)
        {
            await unitOfWork.RollbackAsync();
            throw new InvalidOperationException($"{TrackerName}-{eventDto.Id}", ex);
        }
    }
}
