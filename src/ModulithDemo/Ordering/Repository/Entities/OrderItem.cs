namespace Adnc.Modulith.Ordering.Repository.Entities;

public class OrderItem : EfEntity
{
    public long OrderId { get; set; }

    public long ProductId { get; set; }

    public int Quantity { get; set; }
}
