namespace Adnc.Demo.Ord.Domain.Aggregates.OrderAggregate;

public record OrderItemProduct : ValueObject
{
    private OrderItemProduct()
    {
        Name = string.Empty;
    }

    public OrderItemProduct(long id, long itemId, string name, decimal price)
    {
        if (id <= 0)
        {
            throw new DomainValidationException($"{nameof(id)} must be greater than zero.");
        }

        if (itemId <= 0)
        {
            throw new DomainValidationException($"{nameof(itemId)} must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainValidationException($"{nameof(name)} cannot be null or whitespace.");
        }

        if (price <= 0)
        {
            throw new DomainValidationException($"{nameof(price)} must be greater than zero.");
        }

        Id = id;
        ItemId = itemId;
        Name = name;
        Price = price;
    }

    public long Id { get; }

    public long ItemId { get; }

    public string Name { get; }

    public decimal Price { get; }
}
