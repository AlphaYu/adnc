using Adnc.Demo.Remote.Event;
using Adnc.Demo.Whse.Application.Services;
using Adnc.Demo.Whse.Repository.Entities;
using Adnc.Infra.EventBus.Tracker;
using Adnc.Shared.Application.Subscribers;

namespace Adnc.Demo.Whse.Application.Subscribers;

public sealed class OrderCreatedEventSubscriber(
    WarehouseService wareHouserSrv,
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
        => ExecuteInTransactionAsync(eventDto, distributed: true);

    protected override Task HandleCoreAsync(OrderCreatedEvent eventDto)
        => wareHouserSrv.BlockQtyAsync(eventDto);
}
