namespace Adnc.Modulith.Customer.Application.Subscribers;

internal sealed class CustomerBalanceRefundRequestedEventSubscriber(
    IMessageTracker<EventTracker> tracker,
    IUnitOfWork unitOfWork,
    IEfRepository<Repository.Entities.Customer> customerRepo,
    IEfRepository<TransactionLog> transactionLogRepo,
    IEventPublisher eventPublisher,
    ILogger<CustomerBalanceRefundRequestedEventSubscriber> logger)
    : AbstractEventSubscriber<CustomerBalanceRefundRequestedEvent, EventTracker>(tracker, unitOfWork), ICapSubscribe
{
    protected override string TrackerName => "modulith.customer.balance-refund-requested.v1";

    [CapSubscribe(nameof(CustomerBalanceRefundRequestedEvent), Group = GroupConsts.Default)]
    public override Task HandleAsync(CustomerBalanceRefundRequestedEvent eventDto)
        => ExecuteInTransactionAsync(eventDto);

    protected override async Task HandleCoreAsync(CustomerBalanceRefundRequestedEvent dto)
    {
        var customer = await customerRepo.FetchAsync(x => x.Id == dto.CustomerId, noTracking: false);
        if (customer is null)
        {
            throw new InvalidOperationException($"The customer {dto.CustomerId} does not exist.");
        }

        var originalBalance = customer.Balance;
        customer.Balance += dto.Amount;
        await customerRepo.UpdateAsync(customer);

        var transactionLog = new TransactionLog
        {
            Id = IdGenerater.GetNextId(),
            CustomerId = customer.Id,
            Account = customer.Account,
            ExchangeType = ExchangeBehavior.Recharge,
            ExchageStatus = ExchageStatus.Finished,
            ChangingAmount = originalBalance,
            Amount = dto.Amount,
            ChangedAmount = customer.Balance,
            Remark = $"refund:{dto.OrderId}"
        };
        await transactionLogRepo.InsertAsync(transactionLog);

        var refundedEvent = new CustomerBalanceRefundedEvent
        {
            Id = IdGenerater.GetNextId(),
            EventSource = nameof(HandleAsync),
            OrderId = dto.OrderId,
            CustomerId = customer.Id,
            Amount = dto.Amount
        };
        await eventPublisher.PublishAsync(refundedEvent);

        logger.LogInformation("Refunded customer {CustomerId} balance for order {OrderId}.", customer.Id, dto.OrderId);
    }
}
