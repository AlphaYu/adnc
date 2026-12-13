using Adnc.Demo.Ord.Domain.Entities;
using Adnc.Demo.Remote.Event;
using Adnc.Infra.EventBus.Tracker;
using Adnc.Shared.Application.Subscribers;

namespace Adnc.Demo.Ord.Application.EventSubscribers;

public sealed class WarehouseQtyBlockedEventSubscriber(
    IOrderService orderSrv,
    IMessageTracker<EventTracker> tracker,
    IUnitOfWork unitOfWork)
    : AbstractEventSubscriber<WarehouseQtyBlockedEvent, EventTracker>(tracker, unitOfWork), ICapSubscribe
{
    protected override string TrackerName => "ord.warehouse-qty-blocked.v1";

    /// <summary>
    /// Subscribe to inventory reservation events
    /// </summary>
    /// <param name="eventDto"></param>
    /// <returns></returns>
    [CapSubscribe(nameof(WarehouseQtyBlockedEvent))]
    public override Task HandleAsync(WarehouseQtyBlockedEvent eventDto)
    {
        eventDto.TrimStringFields();
        return ExecuteInTransactionAsync(eventDto);
    }

    protected override Task HandleCoreAsync(WarehouseQtyBlockedEvent eventDto)
        => orderSrv.MarkCreatedStatusAsync(eventDto);
}
