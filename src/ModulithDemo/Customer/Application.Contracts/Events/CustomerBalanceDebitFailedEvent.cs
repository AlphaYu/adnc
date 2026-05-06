using Adnc.Infra.EventBus;

namespace Adnc.Modulith.Customer.Application.Contracts.Events;

public class CustomerBalanceDebitFailedEvent : BaseEvent
{
    public long OrderId { get; set; }

    public long CustomerId { get; set; }

    public decimal Amount { get; set; }

    public string Reason { get; set; } = string.Empty;
}
