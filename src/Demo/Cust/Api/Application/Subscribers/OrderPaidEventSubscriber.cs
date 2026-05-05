using Adnc.Demo.Remote.Event;
using Adnc.Infra.EventBus.Tracker;

namespace Adnc.Demo.Cust.Api.Application.Subscribers;

public sealed partial class OrderPaidEventSubscriber(IMessageTracker<EventTracker> tracker, IUnitOfWorkFactory unitOfWorkFactory, ILogger<OrderPaidEventSubscriber> logger) : ICapSubscribe
{
    /// <summary>
    /// Subscribe to payment events
    /// </summary>
    /// <param name="eventDto"></param>
    /// <returns></returns>
    [CapSubscribe(nameof(OrderPaidEvent))]
    public async Task HandleOrderPaidEvent(OrderPaidEvent eventDto)
    {
        eventDto.TrimStringFields();

        var eventId = eventDto.Id;
        var eventHandler = nameof(HandleOrderPaidEvent);
        var hasProcessed = await tracker.HasProcessedAsync(eventId, eventHandler);
        if (hasProcessed)
        {
            return;
        }

        var unitOfWork = unitOfWorkFactory.Create<EventTracker>();
        try
        {
            unitOfWork.BeginTransaction();

            logger.LogInformation("------Start processing [{eventId}]------", eventId);
            //TODO
            //
            //
            logger.LogInformation("------Completed processing [{eventId}]------", eventId);

            await tracker.MarkAsProcessedAsync(eventId, eventHandler);

            await unitOfWork.CommitAsync();
        }
        catch (Exception ex)
        {
            await unitOfWork.RollbackAsync();
            throw new InvalidOperationException($"{eventHandler}-{eventId}", ex);
        }
    }
}
