using Adnc.Infra.EventBus;

namespace Adnc.Modulith.Ordering.Application.Contracts.Events;

public class OrderSubmittedEvent : BaseEvent
{
    public long OrderId { get; set; }

    public long CustomerId { get; set; }

    public long ProductId { get; set; }

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal TotalAmount { get; set; }
}
