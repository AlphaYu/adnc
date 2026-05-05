using Adnc.Infra.EventBus;
using Adnc.Infra.EventBus.Tracker;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace Adnc.Shared.Application.Trackers;

public class DbEFCoreTracker<TEventTracker>(IEfRepository<TEventTracker> trackerRepo) : IMessageTracker<TEventTracker>
    where TEventTracker : BaseEventTracker, new()
{
    public IEfRepository<TEventTracker> _trackerRepo = trackerRepo;

    public TrackerKind Kind => TrackerKind.Db;

    public async Task<bool> TryAcquireAsync(long eventId, string trackerName)
    {
        try
        {
            await _trackerRepo.InsertAsync(new TEventTracker
            {
                Id = IdGenerater.GetNextId(),
                EventId = eventId,
                TrackerName = trackerName
            });

            return true;
        }
        catch (DbUpdateException ex) when (IsDuplicateTrackerConflict(ex))
        {
            return false;
        }
    }

    public async Task<bool> TryAcquireAsync(IEvent eventModel)
    {
        return await TryAcquireAsync(eventModel.Id, eventModel.EventTarget);
    }

    private static bool IsDuplicateTrackerConflict(DbUpdateException ex)
    {
        return ex.InnerException switch
        {
            MySqlException mysqlEx when mysqlEx.Number == 1062 => true,
            SqlException sqlEx when sqlEx.Number is 2601 or 2627 => true,
            _ => ex.InnerException?.Message.Contains("uk_eventid_trackername", StringComparison.OrdinalIgnoreCase) == true
              || ex.InnerException?.Message.Contains("UNIQUE constraint failed", StringComparison.OrdinalIgnoreCase) == true
              || ex.InnerException?.Message.Contains("duplicate", StringComparison.OrdinalIgnoreCase) == true
        };
    }
}
