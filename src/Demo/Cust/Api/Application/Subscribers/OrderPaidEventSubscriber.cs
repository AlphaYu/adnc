using Adnc.Demo.Remote.Event;
using Adnc.Infra.EventBus.Tracker;
using Adnc.Shared.Application.Subscribers;

namespace Adnc.Demo.Cust.Api.Application.Subscribers;

public sealed partial class OrderPaidEventSubscriber(
    IMessageTracker<EventTracker> tracker,
    IUnitOfWork unitOfWork,
    ILogger<OrderPaidEventSubscriber> logger)
    : AbstractEventSubscriber<OrderPaidEvent, EventTracker>(tracker, unitOfWork), ICapSubscribe
{
    protected override string TrackerName => "cust.order-paid.v1";

    /// <summary>
    /// Subscribe to payment events
    /// </summary>
    /// <param name="eventDto"></param>
    /// <returns></returns>
    [CapSubscribe(nameof(OrderPaidEvent))]
    public override Task HandleAsync(OrderPaidEvent eventDto)
    {
        eventDto.TrimStringFields();
        return ExecuteInTransactionAsync(eventDto);
    }

    protected override Task HandleCoreAsync(OrderPaidEvent eventDto)
    {
        logger.LogInformation("------Start processing [{eventId}]------", eventDto.Id);
        //TODO
        //
        //
        logger.LogInformation("------Completed processing [{eventId}]------", eventDto.Id);
        return Task.CompletedTask;
    }
}
