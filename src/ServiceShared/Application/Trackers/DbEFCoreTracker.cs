using Adnc.Infra.EventBus;
using Adnc.Infra.EventBus.Tracker;

namespace Adnc.Shared.Application.Trackers;

public class DbEFCoreTracker<TEventTracker>(IEfRepository<TEventTracker> trackerRepo) : IMessageTracker<TEventTracker>
    where TEventTracker : BaseEventTracker, new()
{
    public IEfRepository<TEventTracker> _trackerRepo = trackerRepo;

    public TrackerKind Kind => TrackerKind.Db;

    public async Task<bool> HasProcessedAsync(long eventId, string trackerName)
    {
        return await _trackerRepo.AnyAsync(x => x.EventId == eventId && x.TrackerName == trackerName, true);
    }

    public async Task MarkAsProcessedAsync(long eventId, string trackerName)
    {
        await _trackerRepo.InsertAsync(new TEventTracker
        {
            Id = IdGenerater.GetNextId(),
            EventId = eventId,
            TrackerName = trackerName
        });
    }

    public async Task<bool> HasProcessedAsync(IEvent eventModel)
    {
        return await HasProcessedAsync(eventModel.Id, eventModel.EventTarget);
    }

    public async Task MarkAsProcessedAsync(IEvent eventModel)
    {
        await MarkAsProcessedAsync(eventModel.Id, eventModel.EventTarget);
    }
}
