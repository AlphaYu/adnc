using Adnc.Demo.Remote.Event;
using Adnc.Infra.EventBus.Tracker;

namespace Adnc.Demo.Cust.Api.Application.Subscribers;

public sealed partial class CustomerRechargedEventSubscriber(IMessageTracker<EventTracker> tracker, IUnitOfWork unitOfWork, IEfRepository<Finance> finaceRepo, IEfRepository<TransactionLog> transactionLogRepo) : ICapSubscribe
{
    private const string TrackerName = "cust.customer-recharged.v1";

    /// <summary>
    /// Subscribe to recharge events
    /// </summary>
    /// <param name="eventDto"></param>
    /// <returns></returns>
    [CapSubscribe(nameof(CustomerRechargedEvent))]
    public async Task HandleCustomerRechargedEvent(CustomerRechargedEvent eventDto)
    {
        eventDto.TrimStringFields();
        eventDto.EventTarget = TrackerName;

        var eventId = eventDto.Id;
        var transLog = await transactionLogRepo.FetchAsync(x => x.Id == eventDto.TransactionLogId, noTracking: false);
        if (transLog is null)
        {
            return;
        }

        var finance = await finaceRepo.FetchAsync(x => x.Id == eventDto.CustomerId, noTracking: false);
        if (finance is null)
        {
            return;
        }

        var started = false;
        try
        {
            unitOfWork.BeginTransaction();
            started = true;

            var acquired = await tracker.TryAcquireAsync(eventDto);
            if (!acquired)
            {
                started = false;
                await unitOfWork.RollbackAsync();
                return;
            }

            var originalBalance = finance.Balance;
            var changedBalance = originalBalance + eventDto.Amount;
            finance.Balance = changedBalance;
            await finaceRepo.UpdateAsync(finance);

            transLog.ExchageStatus = ExchageStatus.Finished;
            transLog.ChangingAmount = originalBalance;
            transLog.ChangedAmount = changedBalance;
            await transactionLogRepo.UpdateAsync(transLog);

            await unitOfWork.CommitAsync();
        }
        catch (Exception ex)
        {
            var failure = started && unitOfWork.IsStartingUow
                ? await unitOfWork.RollbackAfterFailureAsync(ex)
                : ex;
            throw new InvalidOperationException($"{TrackerName}-{eventId}", failure);
        }
    }
}
