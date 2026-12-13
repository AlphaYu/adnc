using Adnc.Demo.Remote.Event;
using Adnc.Infra.EventBus.Tracker;
using Adnc.Shared.Application.Subscribers;

namespace Adnc.Demo.Cust.Api.Application.Subscribers;

public sealed partial class CustomerRechargedEventSubscriber(
    IMessageTracker<EventTracker> tracker,
    IUnitOfWork unitOfWork,
    IEfRepository<Finance> finaceRepo,
    IEfRepository<TransactionLog> transactionLogRepo)
    : AbstractEventSubscriber<CustomerRechargedEvent, EventTracker>(tracker, unitOfWork), ICapSubscribe
{
    protected override string TrackerName => "cust.customer-recharged.v1";

    /// <summary>
    /// Subscribe to recharge events
    /// </summary>
    /// <param name="eventDto"></param>
    /// <returns></returns>
    [CapSubscribe(nameof(CustomerRechargedEvent))]
    public override Task HandleAsync(CustomerRechargedEvent eventDto)
    {
        eventDto.TrimStringFields();
        return ExecuteInTransactionAsync(eventDto);
    }

    protected override async Task HandleCoreAsync(CustomerRechargedEvent eventDto)
    {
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

        var originalBalance = finance.Balance;
        var changedBalance = originalBalance + eventDto.Amount;
        finance.Balance = changedBalance;
        await finaceRepo.UpdateAsync(finance);

        transLog.ExchageStatus = ExchageStatus.Finished;
        transLog.ChangingAmount = originalBalance;
        transLog.ChangedAmount = changedBalance;
        await transactionLogRepo.UpdateAsync(transLog);
    }
}
