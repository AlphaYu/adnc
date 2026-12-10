namespace Adnc.Modulith.Ordering.Application.Subscribers;

internal sealed class CustomerBalanceRefundedEventSubscriber(
    IMessageTracker<EventTracker> tracker,
    IUnitOfWork unitOfWork,
    IEfRepository<Order> orderRepo,
    ILogger<CustomerBalanceRefundedEventSubscriber> logger)
    : AbstractEventSubscriber<CustomerBalanceRefundedEvent, EventTracker>(tracker, unitOfWork), ICapSubscribe
{
    protected override string TrackerName => "modulith.ordering.customer-balance-refunded.v1";

    [CapSubscribe(nameof(CustomerBalanceRefundedEvent), Group = GroupConsts.Default)]
    public override Task HandleAsync(CustomerBalanceRefundedEvent eventDto)
        => ExecuteInTransactionAsync(eventDto);

    protected override async Task HandleCoreAsync(CustomerBalanceRefundedEvent dto)
    {
        var order = await orderRepo.FetchAsync(x => x.Id == dto.OrderId, noTracking: false);
        if (order is null)
        {
            throw new InvalidOperationException($"The order {dto.OrderId} does not exist.");
        }

        order.CustomerCompensated = true;
        order.LastEventId = dto.Id;
        order.LastEventName = nameof(CustomerBalanceRefundedEvent);
        OrderSagaTraceHelper.Append(order, dto.Id, nameof(CustomerBalanceRefundedEvent), "Compensated");
        await OrderCompensationHelper.UpdateFinalStatusAsync(order, orderRepo);

        logger.LogInformation("Marked order {OrderId} customer compensation completed.", order.Id);
    }
}
