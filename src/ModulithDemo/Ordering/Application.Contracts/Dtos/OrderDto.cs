namespace Adnc.Modulith.Ordering.Application.Contracts.Dtos;

public class OrderCreationDto
{
    public long CustomerId { get; set; }

    public long ProductId { get; set; }

    public int Quantity { get; set; }
}

public class OrderDto
{
    public long Id { get; set; }

    public long CustomerId { get; set; }

    public long ProductId { get; set; }

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal TotalAmount { get; set; }

    public bool CustomerConfirmed { get; set; }

    public bool CatalogConfirmed { get; set; }

    public bool CustomerFailed { get; set; }

    public bool CatalogFailed { get; set; }

    public bool CustomerCompensated { get; set; }

    public bool CatalogCompensated { get; set; }

    public bool CustomerCompensationRequested { get; set; }

    public bool CatalogCompensationRequested { get; set; }

    public string? CustomerFailureReason { get; set; }

    public string? CatalogFailureReason { get; set; }

    public long LastEventId { get; set; }

    public string? LastEventName { get; set; }

    public int CustomerCompensationRetryCount { get; set; }

    public int CatalogCompensationRetryCount { get; set; }

    public DateTime? CustomerCompensationLastAttemptAt { get; set; }

    public DateTime? CatalogCompensationLastAttemptAt { get; set; }

    public DateTime? CompensationTimeoutAt { get; set; }

    public bool CompensationTimedOut { get; set; }

    public List<SagaTraceEntryDto> SagaTrace { get; set; } = [];

    public string Status { get; set; } = string.Empty;
}

public class SagaTraceEntryDto
{
    public long EventId { get; set; }

    public string EventName { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public string? Reason { get; set; }

    public DateTime OccurredAt { get; set; }
}
