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

    public string Status { get; set; } = string.Empty;
}
