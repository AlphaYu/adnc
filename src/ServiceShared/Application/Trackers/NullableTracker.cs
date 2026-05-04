using Adnc.Infra.EventBus;
using Adnc.Infra.EventBus.Tracker;

namespace Adnc.Shared.Application.Trackers;

public class NullableTracker : IMessageTracker
{
    public TrackerKind Kind => TrackerKind.Null;
    public async Task<bool> HasProcessedAsync(long eventId, string trackerName) => await Task.FromResult(false);
    public async Task MarkAsProcessedAsync(long eventId, string trackerName) => await Task.CompletedTask;
    public async Task<bool> HasProcessedAsync(IEvent eventModel) => await Task.FromResult(false);
    public async Task MarkAsProcessedAsync(IEvent eventModel) => await Task.CompletedTask;
}
