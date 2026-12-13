using Adnc.Demo.Remote.Event;
using Adnc.Demo.Whse.Domain.Entities;
using Adnc.Infra.EventBus.Tracker;
using Adnc.Shared.Application.Subscribers;

namespace Adnc.Demo.Whse.Application.Subscribers;

public sealed class OrderCreatedEventSubscriber(
    IWarehouseService wareHouserSrv,
    IMessageTracker<EventTracker> tracker,
    IUnitOfWork unitOfWork)
    : AbstractEventSubscriber<OrderCreatedEvent, EventTracker>(tracker, unitOfWork), ICapSubscribe
{
    protected override string TrackerName => "whse.order-created.v1";

    /// <summary>
    /// Subscribe to order creation events
    /// </summary>
    /// <param name="eventDto"></param>
    /// <returns></returns>
    [CapSubscribe(nameof(OrderCreatedEvent))]
    public override Task HandleAsync(OrderCreatedEvent eventDto)
    {
        eventDto.TrimStringFields();
        return ExecuteInTransactionAsync(eventDto);
    }

    protected override Task HandleCoreAsync(OrderCreatedEvent eventDto)
        => wareHouserSrv.BlockQtyAsync(eventDto);
}
