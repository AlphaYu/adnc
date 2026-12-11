using Adnc.Demo.Remote.Event;
using Adnc.Infra.EventBus.Tracker;

namespace Adnc.Demo.Cust.Api.Application.Subscribers;

public sealed partial class OrderPaidEventSubscriber(IMessageTracker<EventTracker> tracker, IUnitOfWork unitOfWork, ILogger<OrderPaidEventSubscriber> logger) : ICapSubscribe
{
    private const string TrackerName = "cust.order-paid.v1";

    /// <summary>
    /// Subscribe to payment events
    /// </summary>
    /// <param name="eventDto"></param>
    /// <returns></returns>
    [CapSubscribe(nameof(OrderPaidEvent))]
    public async Task HandleOrderPaidEvent(OrderPaidEvent eventDto)
    {
        eventDto.TrimStringFields();
        eventDto.EventTarget = TrackerName;

        var eventId = eventDto.Id;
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

            logger.LogInformation("------Start processing [{eventId}]------", eventId);
            //TODO
            //
            //
            logger.LogInformation("------Completed processing [{eventId}]------", eventId);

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
