using Adnc.Demo.Remote.Event;
using Adnc.Demo.Whse.Domain.Entities;
using Adnc.Infra.EventBus.Tracker;

namespace Adnc.Demo.Whse.Application.Subscribers;

public sealed class OrderCreatedEventSubscriber(IWarehouseService wareHouserSrv, IMessageTracker<EventTracker> tracker) : ICapSubscribe
{
    /// <summary>
    /// Subscribe to order creation events
    /// </summary>
    /// <param name="eventDto"></param>
    /// <returns></returns>
    [CapSubscribe(nameof(OrderCreatedEvent))]
    public async Task ProcessOrderCreatedEvent(OrderCreatedEvent eventDto)
    {
        eventDto.EventTarget = MethodBase.GetCurrentMethod()?.GetMethodName() ?? string.Empty;
        var hasProcessed = await tracker.HasProcessedAsync(eventDto);
        if (!hasProcessed)
        {
            await wareHouserSrv.BlockQtyAsync(eventDto, tracker);
        }
    }
}
