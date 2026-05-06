namespace Adnc.Modulith.Customer.Application.Subscribers;

public sealed class OrderSubmittedEventSubscriber(
    IMessageTracker<EventTracker> tracker,
    IUnitOfWork unitOfWork,
    IEfRepository<Repository.Entities.Customer> customerRepo,
    IEfRepository<TransactionLog> transactionLogRepo,
    IEventPublisher eventPublisher,
    ILogger<OrderSubmittedEventSubscriber> logger) : ICapSubscribe
{
    private const string TrackerName = "modulith.customer.order-submitted.v1";

    [CapSubscribe(nameof(OrderSubmittedEvent), Group = GroupConsts.Default)]
    public async Task HandleAsync(OrderSubmittedEvent eventDto)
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
                var failedEvent = new CustomerBalanceDebitFailedEvent
                {
                    Id = IdGenerater.GetNextId(),
                    EventSource = nameof(HandleAsync),
                    OrderId = eventDto.OrderId,
                    CustomerId = eventDto.CustomerId,
                    Amount = eventDto.TotalAmount,
                    Reason = "CustomerNotFound"
                };
                await eventPublisher.PublishAsync(failedEvent);
                await unitOfWork.CommitAsync();
                return;
            }

            if (customer.Balance < eventDto.TotalAmount)
            {
                var failedEvent = new CustomerBalanceDebitFailedEvent
                {
                    Id = IdGenerater.GetNextId(),
                    EventSource = nameof(HandleAsync),
                    OrderId = eventDto.OrderId,
                    CustomerId = customer.Id,
                    Amount = eventDto.TotalAmount,
                    Reason = "InsufficientBalance"
                };
                await eventPublisher.PublishAsync(failedEvent);
                await unitOfWork.CommitAsync();
                return;
            }

            var originalBalance = customer.Balance;
            customer.Balance -= eventDto.TotalAmount;
            await customerRepo.UpdateAsync(customer);

            var transactionLog = new TransactionLog
            {
                Id = IdGenerater.GetNextId(),
                CustomerId = customer.Id,
                Account = customer.Account,
                ExchangeType = ExchangeBehavior.Order,
                ExchageStatus = ExchageStatus.Finished,
                ChangingAmount = originalBalance,
                Amount = eventDto.TotalAmount,
                ChangedAmount = customer.Balance,
                Remark = $"order:{eventDto.OrderId}"
            };
            await transactionLogRepo.InsertAsync(transactionLog);

            var confirmedEvent = new CustomerBalanceDebitedEvent
            {
                Id = IdGenerater.GetNextId(),
                EventSource = nameof(HandleAsync),
                OrderId = eventDto.OrderId,
                CustomerId = customer.Id,
                Amount = eventDto.TotalAmount
            };
            await eventPublisher.PublishAsync(confirmedEvent);

            logger.LogInformation("Deducted customer {CustomerId} balance for order {OrderId}.", customer.Id, eventDto.OrderId);
            await unitOfWork.CommitAsync();
        }
        catch (Exception ex)
        {
            await unitOfWork.RollbackAsync();
            throw new InvalidOperationException($"{TrackerName}-{eventDto.Id}", ex);
        }
    }
}
