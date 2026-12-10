namespace Adnc.Modulith.Ordering.Application.Subscribers;

internal sealed class CustomerBalanceDebitedEventSubscriber(
    IMessageTracker<EventTracker> tracker,
    IUnitOfWork unitOfWork,
    IEfRepository<Order> orderRepo,
    IEventPublisher eventPublisher,
    ILogger<CustomerBalanceDebitedEventSubscriber> logger)
    : AbstractEventSubscriber<CustomerBalanceDebitedEvent, EventTracker>(tracker, unitOfWork), ICapSubscribe
{
    protected override string TrackerName => "modulith.ordering.customer-balance-debited.v1";

    [CapSubscribe(nameof(CustomerBalanceDebitedEvent), Group = GroupConsts.Default)]
    public override Task HandleAsync(CustomerBalanceDebitedEvent eventDto)
        => ExecuteInTransactionAsync(eventDto);

    protected override async Task HandleCoreAsync(CustomerBalanceDebitedEvent dto)
    {
        var order = await orderRepo.FetchAsync(x => x.Id == dto.OrderId, noTracking: false);
        if (order is null)
        {
            throw new InvalidOperationException($"The order {dto.OrderId} does not exist.");
        }

        order.CustomerConfirmed = true;
        order.LastEventId = dto.Id;
        order.LastEventName = nameof(CustomerBalanceDebitedEvent);
        OrderSagaTraceHelper.Append(order, dto.Id, nameof(CustomerBalanceDebitedEvent), "Confirmed");
        if (order.CatalogFailed)
        {
            if (!order.CustomerCompensationRequested)
            {
                order.CustomerCompensationRequested = true;
                order.CompensationTimeoutAt = DateTime.UtcNow.AddMinutes(30);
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
        }
        OrderStatusTransitions.ApplyCustomerConfirmed(order);
        await orderRepo.UpdateAsync(order);

        logger.LogInformation("Updated order {OrderId} after customer debit confirmation.", order.Id);
    }
}
