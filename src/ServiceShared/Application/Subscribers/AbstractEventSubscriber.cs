using Adnc.Infra.EventBus;
using Adnc.Infra.EventBus.Tracker;
using Adnc.Infra.Repository;

namespace Adnc.Shared.Application.Subscribers;

public abstract class AbstractEventSubscriber<TEvent, TEventTracker>(
    IMessageTracker<TEventTracker> tracker,
    IUnitOfWork unitOfWork)
    where TEvent : class, IEvent
    where TEventTracker : class, new()
{
    protected abstract string TrackerName { get; }

    /// <summary>
    /// CAP subscription entry point implemented by the concrete subscriber.
    /// Derived classes should keep this override as a thin wrapper that applies the subscription
    /// attribute and delegates to <see cref="ExecuteInTransactionAsync(TEvent, bool)"/>.
    /// </summary>
    public abstract Task HandleAsync(TEvent eventDto);

    protected abstract Task HandleCoreAsync(TEvent eventDto);

    protected virtual Task OnDuplicateAsync(TEvent eventDto) => Task.CompletedTask;

    protected virtual Task OnBeforeCommitAsync(TEvent eventDto) => Task.CompletedTask;

    protected virtual Task OnExceptionAsync(TEvent eventDto, Exception exception) => Task.CompletedTask;

    /// <summary>
    /// Executes a subscriber handler within the standard modulith event-processing transaction.
    /// A successful core-handler return commits the tracker/local changes, an exception rolls them back,
    /// and duplicate messages are rolled back and ignored after idempotency acquisition fails.
    /// </summary>
    protected async Task ExecuteInTransactionAsync(TEvent eventDto, bool distributed = false)
    {
        eventDto.EventTarget = TrackerName;

        var started = false;
        try
        {
            unitOfWork.BeginTransaction(distributed: distributed);
            started = true;

            var acquired = await tracker.TryAcquireAsync(eventDto);
            if (!acquired)
            {
                started = false;
                await unitOfWork.RollbackAsync();
                await OnDuplicateAsync(eventDto);
                return;
            }

            await HandleCoreAsync(eventDto);
            await OnBeforeCommitAsync(eventDto);
            await unitOfWork.CommitAsync();
        }
        catch (Exception ex)
        {
            var dispatchException = started && unitOfWork.HasActiveTransaction
                ? await unitOfWork.RollbackAfterFailureAsync(ex)
                : ex;
            try
            {
                await OnExceptionAsync(eventDto, ex);
            }
            catch (Exception hookEx)
            {
                dispatchException = new AggregateException(dispatchException, hookEx);
            }

            throw new InvalidOperationException($"{TrackerName}-{eventDto.Id}", dispatchException);
        }
    }
}
