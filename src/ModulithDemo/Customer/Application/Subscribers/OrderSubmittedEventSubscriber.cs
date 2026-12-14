namespace Adnc.Modulith.Customer.Application.Subscribers;

internal sealed class OrderSubmittedEventSubscriber(
    IMessageTracker<EventTracker> tracker,
    IUnitOfWork unitOfWork,
    IEfRepository<Repository.Entities.Customer> customerRepo,
    IEfRepository<TransactionLog> transactionLogRepo,
    IEventPublisher eventPublisher,
    ILogger<OrderSubmittedEventSubscriber> logger)
    : AbstractEventSubscriber<OrderSubmittedEvent, EventTracker>(tracker, unitOfWork), ICapSubscribe
{
    protected override string TrackerName => "modulith.customer.order-submitted.v1";

    [CapSubscribe(nameof(OrderSubmittedEvent), Group = GroupConsts.Default)]
    public override Task HandleAsync(OrderSubmittedEvent eventDto)
        => ExecuteInTransactionAsync(eventDto, distributed: true);

    protected override async Task HandleCoreAsync(OrderSubmittedEvent dto)
    {
        var customer = await customerRepo.FetchAsync(x => x.Id == dto.CustomerId, noTracking: false);
        if (customer is null)
        {
            var failedEvent = new CustomerBalanceDebitFailedEvent
            {
                Id = IdGenerater.GetNextId(),
                EventSource = nameof(HandleAsync),
                OrderId = dto.OrderId,
                CustomerId = dto.CustomerId,
                Amount = dto.TotalAmount,
                Reason = "CustomerNotFound"
            };
            await eventPublisher.PublishAsync(failedEvent);
            return;
        }

        if (customer.Balance < dto.TotalAmount)
        {
            var failedEvent = new CustomerBalanceDebitFailedEvent
            {
                Id = IdGenerater.GetNextId(),
                EventSource = nameof(HandleAsync),
                OrderId = dto.OrderId,
                CustomerId = customer.Id,
                Amount = dto.TotalAmount,
                Reason = "InsufficientBalance"
            };
            await eventPublisher.PublishAsync(failedEvent);
            return;
        }

        var originalBalance = customer.Balance;
        customer.Balance -= dto.TotalAmount;
        await customerRepo.UpdateAsync(customer);

        var transactionLog = new TransactionLog
        {
            Id = IdGenerater.GetNextId(),
            CustomerId = customer.Id,
            Account = customer.Account,
            ExchangeType = ExchangeBehavior.Order,
            ExchageStatus = ExchageStatus.Finished,
            ChangingAmount = originalBalance,
            Amount = dto.TotalAmount,
            ChangedAmount = customer.Balance,
            Remark = $"order:{dto.OrderId}"
        };
        await transactionLogRepo.InsertAsync(transactionLog);

        var confirmedEvent = new CustomerBalanceDebitedEvent
        {
            Id = IdGenerater.GetNextId(),
            EventSource = nameof(HandleAsync),
            OrderId = dto.OrderId,
            CustomerId = customer.Id,
            Amount = dto.TotalAmount
        };
        await eventPublisher.PublishAsync(confirmedEvent);

        logger.LogInformation("Deducted customer {CustomerId} balance for order {OrderId}.", customer.Id, dto.OrderId);
    }
}
