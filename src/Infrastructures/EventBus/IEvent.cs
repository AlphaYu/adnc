namespace Adnc.Infra.EventBus;

public interface IEvent
{
    /// <summary>
    /// Event ID
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// Stable consumer identifier for idempotent processing
    /// </summary>
    public string EventTarget { get; set; }
}
