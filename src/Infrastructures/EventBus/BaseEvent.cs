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

[Serializable]
public abstract class BaseEvent : IEvent
{
    public BaseEvent()
    {
    }

    public BaseEvent(long id, string source)
    {
        Id = id;
        EventSource = source;
    }

    /// <summary>
    /// Event ID
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// Time when the event occurred
    /// </summary>
    public DateTime OccurredDate { get; set; } = DateTime.Now;

    /// <summary>
    /// Method that triggered the event
    /// </summary>
    public string EventSource { get; set; } = string.Empty;

    /// <summary>
    /// Stable consumer identifier for idempotent processing
    /// </summary>
    public string EventTarget { get; set; } = string.Empty;
}

[Serializable]
public class BaseEvent<TData> : BaseEvent
    where TData : class
{
    public BaseEvent()
        : base()
    {
    }

    public BaseEvent(long id, TData data, string source)
        : base(id, source)
    {
        Data = data;
    }

    /// <summary>
    /// Event payload
    /// </summary>
    public TData Data { get; set; } = default!;
}
