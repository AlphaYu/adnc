namespace Adnc.Modulith.Customer.Application.Subscribers;

public sealed class CustomerBalanceRefundRequestedEventSubscriber(
    IMessageTracker<EventTracker> tracker,
    IUnitOfWork unitOfWork,
    IEfRepository<Repository.Entities.Customer> customerRepo,
    IEfRepository<TransactionLog> transactionLogRepo,
    IEventPublisher eventPublisher,
    ILogger<CustomerBalanceRefundRequestedEventSubscriber> logger) : ICapSubscribe
{
    private const string TrackerName = "modulith.customer.balance-refund-requested.v1";

    [CapSubscribe(nameof(CustomerBalanceRefundRequestedEvent), Group = GroupConsts.Default)]
    public async Task HandleAsync(CustomerBalanceRefundRequestedEvent eventDto)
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

            var customer = await customerRepo.FetchAsync(x => x.Id == eventDto.CustomerId, noTracking: false);
            if (customer is null)
            {
                throw new InvalidOperationException($"The customer {eventDto.CustomerId} does not exist.");
            }

            var originalBalance = customer.Balance;
            customer.Balance += eventDto.Amount;
            await customerRepo.UpdateAsync(customer);

            var transactionLog = new TransactionLog
            {
                Id = IdGenerater.GetNextId(),
                CustomerId = customer.Id,
                Account = customer.Account,
                ExchangeType = ExchangeBehavior.Recharge,
                ExchageStatus = ExchageStatus.Finished,
                ChangingAmount = originalBalance,
                Amount = eventDto.Amount,
                ChangedAmount = customer.Balance,
                Remark = $"refund:{eventDto.OrderId}"
            };
            await transactionLogRepo.InsertAsync(transactionLog);

            var refundedEvent = new CustomerBalanceRefundedEvent
            {
                Id = IdGenerater.GetNextId(),
                EventSource = nameof(HandleAsync),
                OrderId = eventDto.OrderId,
                CustomerId = customer.Id,
                Amount = eventDto.Amount
            };
            await eventPublisher.PublishAsync(refundedEvent);

            logger.LogInformation("Refunded customer {CustomerId} balance for order {OrderId}.", customer.Id, eventDto.OrderId);
            await unitOfWork.CommitAsync();
        }
        catch (Exception ex)
        {
            await unitOfWork.RollbackAsync();
            throw new InvalidOperationException($"{TrackerName}-{eventDto.Id}", ex);
        }
    }
}
