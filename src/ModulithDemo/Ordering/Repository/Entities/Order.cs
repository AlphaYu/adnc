namespace Adnc.Modulith.Ordering.Repository.Entities;

internal class Order : EfFullAuditEntity
{
    public const int Status_MaxLength = 32;
    public const int Reason_MaxLength = 128;
    public const int EventName_MaxLength = 128;
    public const int SagaTrace_MaxLength = 4000;

    public long CustomerId { get; set; }

    public long ProductId { get; set; }

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal TotalAmount { get; set; }

    public bool CustomerConfirmed { get; set; }

    public bool CatalogConfirmed { get; set; }

    public bool CustomerFailed { get; set; }

    public bool CatalogFailed { get; set; }

    public bool CustomerCompensationRequested { get; set; }

    public bool CatalogCompensationRequested { get; set; }

    public bool CustomerCompensated { get; set; }

    public bool CatalogCompensated { get; set; }

    public string? CustomerFailureReason { get; set; }

    public string? CatalogFailureReason { get; set; }

    public long LastEventId { get; set; }

    public string? LastEventName { get; set; }

    public int CustomerCompensationRetryCount { get; set; }

    public int CatalogCompensationRetryCount { get; set; }

    public DateTime? CustomerCompensationLastAttemptAt { get; set; }

    public DateTime? CatalogCompensationLastAttemptAt { get; set; }

    public DateTime? CompensationTimeoutAt { get; set; }

    public string SagaTraceJson { get; set; } = "[]";

    public string Status { get; set; } = OrderStatuses.Submitted;

    public List<OrderItem> Items { get; set; } = [];
}
