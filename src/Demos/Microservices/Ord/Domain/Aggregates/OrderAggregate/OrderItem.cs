namespace Adnc.Demo.Ord.Domain.Aggregates.OrderAggregate;

/// <summary>
/// Order item
/// </summary>
public class OrderItem : DomainEntity
{
    public static readonly int Name_MaxLength = 64;

    private OrderItem()
    {
        Product = default!;
    }

    internal OrderItem(long id, long orderId, OrderItemProduct product, int count)
    {
        Id = id;
        if (orderId <= 0)
        {
            throw new DomainValidationException($"{nameof(orderId)} must be greater than zero.");
        }

        if (product is null)
        {
            throw new DomainValidationException($"{nameof(product)} cannot be null.");
        }

        if (count <= 0)
        {
            throw new DomainValidationException($"{nameof(count)} must be greater than zero.");
        }

        OrderId = orderId;
        Product = product;
        Count = count;
    }

    /// <summary>
    /// Order ID
    /// </summary>
    public long OrderId { get; private set; }

    /// <summary>
    /// Product
    /// </summary>
    public OrderItemProduct Product { get; private set; }

    /// <summary>
    /// Quantity
    /// </summary>
    public int Count { get; private set; }

    internal void ChangeCount(int count)
    {
        if (count <= 0)
        {
            throw new DomainValidationException($"{nameof(count)} must be greater than zero.");
        }

        Count += count;
    }
}
