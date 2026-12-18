namespace Adnc.Demo.Ord.Domain.Services;

/// <summary>
/// Order domain service
/// </summary>
public class OrderManager() : IDomainService
{
    /// <summary>
    /// Create an order
    /// </summary>
    /// <param name="id"></param>
    /// <param name="customerId"></param>
    ///  <param name="items"></param>
    /// <param name="deliveryInfomation"></param>
    /// <param name="remark"></param>
    /// <returns></returns>
    public virtual Order Create(long id, long customerId
        , IEnumerable<(OrderItemProduct Product, int Count)> items
        , OrderReceiver deliveryInfomation
        , string? remark = null)
    {
        var order = new Order(
            id
           , customerId
           , deliveryInfomation
           , remark
        );

        // AddProduct checks whether a duplicate product already exists.
        foreach (var (product, count) in items)
        {
            order.AddProduct(new OrderItemProduct(product.Id, product.ItemId,product.Name, product.Price), count);
        }

        return order;
    }

    /// <summary>
    /// Cancel an order. Unpaid orders can be cancelled.
    /// </summary>
    /// <returns></returns>
    public virtual void Cancel(Order order)
    {
        if (order is null)
        {
            throw new DomainValidationException($"{nameof(order)} cannot be null.");
        }

        order.ChangeStatus(OrderStatusCodes.Canceling, string.Empty);
    }

    /// <summary>
    /// Pay for an order
    /// </summary>
    /// <returns></returns>
    public virtual void Pay(Order order)
    {
        if (order is null)
        {
            throw new DomainValidationException($"{nameof(order)} cannot be null.");
        }

        order.ChangeStatus(OrderStatusCodes.Paying, string.Empty);
    }
}
