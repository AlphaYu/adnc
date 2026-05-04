namespace Adnc.Shared.Repository.EfCoreEntities;

/// <summary>
/// Event tracking/processing information
/// </summary>
/// <remarks>
/// EventId and TrackerName require a composite unique index
/// CREATE UNIQUE INDEX UK_EventId_TrackerNam ON EventTracker(EventId, TrackerName);
/// </remarks>
public abstract class BaseEventTracker : EfBasicAuditEntity
{
    public static readonly int TrackerName_MaxLength = 50;

    public virtual long EventId { get; set; }

    public virtual string TrackerName { get; set; } = string.Empty;
}
