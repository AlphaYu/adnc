namespace Adnc.Infra.EventBus.Tracker;

public interface IMessageTracker
{
    TrackerKind Kind { get; }
    Task<bool> TryAcquireAsync(long eventId, string trackerName);
    Task<bool> TryAcquireAsync(IEvent eventModel);
}

public interface IMessageTracker<T> : IMessageTracker where T : class, new()
{
}
