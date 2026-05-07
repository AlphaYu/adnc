namespace Adnc.Modulith.Ordering.Repository.Entities;

internal class Order : EfFullAuditEntity
{
    public const int Status_MaxLength = 32;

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

    public string Status { get; set; } = OrderStatuses.Submitted;

    public List<OrderItem> Items { get; set; } = [];
}
