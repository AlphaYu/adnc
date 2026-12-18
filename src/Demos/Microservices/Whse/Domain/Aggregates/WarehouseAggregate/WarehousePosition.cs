namespace Adnc.Demo.Whse.Domain.Aggregates.WarehouseAggregate;

public record WarehousePosition : ValueObject
{
    private WarehousePosition()
    {
    }

    internal WarehousePosition(string code, string description)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainValidationException($"{nameof(code)} cannot be null or whitespace.");
        }

        Code = code;
        Description = description is null ? string.Empty : description.Trim();
    }

    public string Code { get; } = string.Empty;

    public string Description { get; } = string.Empty;
}
