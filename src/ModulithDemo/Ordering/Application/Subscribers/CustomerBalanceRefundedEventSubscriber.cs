namespace Adnc.Modulith.Ordering.Application.Subscribers;

public sealed class CustomerBalanceRefundedEventSubscriber(
    IMessageTracker<EventTracker> tracker,
    IUnitOfWork unitOfWork,
    IEfRepository<Order> orderRepo,
    ILogger<CustomerBalanceRefundedEventSubscriber> logger) : ICapSubscribe
{
    private const string TrackerName = "modulith.ordering.customer-balance-refunded.v1";

    [CapSubscribe(nameof(CustomerBalanceRefundedEvent), Group = GroupConsts.Default)]
    public async Task HandleAsync(CustomerBalanceRefundedEvent eventDto)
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

            order.CustomerCompensated = true;
            await OrderCompensationHelper.UpdateFinalStatusAsync(order, orderRepo);

            logger.LogInformation("Marked order {OrderId} customer compensation completed.", order.Id);
            await unitOfWork.CommitAsync();
        }
        catch (Exception ex)
        {
            await unitOfWork.RollbackAsync();
            throw new InvalidOperationException($"{TrackerName}-{eventDto.Id}", ex);
        }
    }
}
