using Adnc.Demo.Ord.Domain.Entities;
using Adnc.Demo.Remote.Event;
using Adnc.Infra.EventBus.Tracker;

namespace Adnc.Demo.Ord.Application.EventSubscribers;

public sealed class WarehouseQtyBlockedEventSubscriber(IOrderService orderSrv, IMessageTracker<EventTracker> tracker) : ICapSubscribe
{
    private const string TrackerName = "ord.warehouse-qty-blocked.v1";

    /// <summary>
    /// Subscribe to inventory reservation events
    /// </summary>
    /// <param name="eventDto"></param>
    /// <returns></returns>
    [CapSubscribe(nameof(WarehouseQtyBlockedEvent))]
    public async Task ProcessWarehouseQtyBlockedEvent(WarehouseQtyBlockedEvent eventDto)
    {
        eventDto.EventTarget = TrackerName;
        await orderSrv.MarkCreatedStatusAsync(eventDto, tracker);
    }
}
