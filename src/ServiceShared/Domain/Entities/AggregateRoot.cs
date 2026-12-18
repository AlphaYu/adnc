namespace Adnc.Shared.Domain.Entities;

public abstract class AggregateRoot : DomainEntity
{
    public byte[] RowVersion { get; set; } = [];
}
