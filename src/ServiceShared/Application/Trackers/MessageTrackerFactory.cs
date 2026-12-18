using Adnc.Infra.EventBus.Tracker;

namespace Adnc.Shared.Application.Trackers;

[Obsolete($"use {nameof(IMessageTracker<object>)}/DbEFCoreTracker instead")]
public sealed class MessageTrackerFactory(IEnumerable<IMessageTracker> trackers)
{
    public IEnumerable<IMessageTracker> _trackers = trackers;

    public IMessageTracker Create(TrackerKind kind = TrackerKind.Db)
    {
        if (_trackers.IsNullOrEmpty())
        {
            return new NullableTracker();
        }

        return _trackers.FirstOrDefault(x => x.Kind == kind) ?? new NullableTracker();
    }
}
