using Adnc.Infra.EventBus;

namespace Adnc.Modulith.Catalog.Application.Contracts.Events;

public class ProductStockDeductFailedEvent : BaseEvent
{
    public long OrderId { get; set; }

    public long ProductId { get; set; }

    public int Quantity { get; set; }

    public string Reason { get; set; } = string.Empty;
}
