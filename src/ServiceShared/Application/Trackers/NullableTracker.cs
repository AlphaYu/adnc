using Adnc.Infra.EventBus;
using Adnc.Infra.EventBus.Tracker;

namespace Adnc.Shared.Application.Trackers;

public class NullableTracker : IMessageTracker
{
    public TrackerKind Kind => TrackerKind.Null;
    public async Task<bool> TryAcquireAsync(long eventId, string trackerName) => await Task.FromResult(true);
    public async Task<bool> TryAcquireAsync(IEvent eventModel) => await Task.FromResult(true);
}
