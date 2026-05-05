using Adnc.Infra.EventBus;
using Adnc.Infra.EventBus.Tracker;

namespace Adnc.Shared.Application.Trackers;

public class RedisTracker : IMessageTracker
{
    public TrackerKind Kind => TrackerKind.Redis;

    public async Task<bool> TryAcquireAsync(long eventId, string trackerName)
    {
        return await Task.FromResult(true);
    }

    public async Task<bool> TryAcquireAsync(IEvent eventModel)
    {
        return await TryAcquireAsync(eventModel.Id, eventModel.EventTarget);
    }
}
