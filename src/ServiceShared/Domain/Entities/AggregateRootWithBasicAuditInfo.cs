namespace Adnc.Shared.Domain.Entities;

public class AggregateRootWithBasicAuditInfo : AggregateRoot
{
    public long CreateBy { get; set; }
    public DateTime CreateTime { get; set; }
}
