namespace Adnc.Demo.Ord.Domain.Aggregates.OrderAggregate;

public record OrderReceiver : ValueObject
{
    public OrderReceiver(string name, string phone, string address)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainValidationException($"{nameof(name)} cannot be null or whitespace.");
        }

        if (string.IsNullOrWhiteSpace(phone))
        {
            throw new DomainValidationException($"{nameof(phone)} cannot be null or whitespace.");
        }

        if (string.IsNullOrWhiteSpace(address))
        {
            throw new DomainValidationException($"{nameof(address)} cannot be null or whitespace.");
        }

        Name = name;
        Phone = phone;
        Address = address;
    }

    /// <summary>
    /// Name
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Phone
    /// </summary>
    public string Phone { get; }

    /// <summary>
    /// Address
    /// </summary>
    public string Address { get; }
}
