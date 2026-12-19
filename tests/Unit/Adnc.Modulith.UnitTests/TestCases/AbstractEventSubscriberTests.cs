using System.Data;
using Adnc.Infra.EventBus;
using Adnc.Infra.EventBus.Tracker;
using Adnc.Infra.Repository;
using Adnc.Shared.Application.Subscribers;

namespace Adnc.Modulith.UnitTests.TestCases;

public sealed class AbstractEventSubscriberTests
{
    [Fact]
    public async Task HandleAsync_when_message_is_duplicate_rolls_back_and_calls_duplicate_hook()
    {
        var tracker = new FakeMessageTracker(false);
        var unitOfWork = new FakeUnitOfWork();
        var subscriber = new FakeEventSubscriber(tracker, unitOfWork);
        var eventDto = new FakeEvent { Id = 1001 };

        await subscriber.HandleAsync(eventDto);

        Assert.Equal("fake-tracker", eventDto.EventTarget);
        Assert.Equal(1, unitOfWork.BeginCount);
        Assert.Equal(1, unitOfWork.RollbackAsyncCount);
        Assert.Equal(0, unitOfWork.CommitAsyncCount);
        Assert.Equal(0, subscriber.CoreHandleCount);
        Assert.Equal(1, subscriber.DuplicateHookCount);
    }

    [Fact]
    public async Task HandleAsync_when_message_is_new_runs_core_handler_before_commit_and_commits_once()
    {
        var tracker = new FakeMessageTracker(true);
        var unitOfWork = new FakeUnitOfWork();
        var subscriber = new FakeEventSubscriber(tracker, unitOfWork);
        var eventDto = new FakeEvent { Id = 1002 };

        await subscriber.HandleAsync(eventDto);

        Assert.Equal("fake-tracker", eventDto.EventTarget);
        Assert.Equal(1, unitOfWork.BeginCount);
        Assert.False(unitOfWork.LastDistributed);
        Assert.Equal(0, unitOfWork.RollbackAsyncCount);
        Assert.Equal(1, unitOfWork.CommitAsyncCount);
        Assert.Equal(1, subscriber.CoreHandleCount);
        Assert.Equal(1, subscriber.BeforeCommitHookCount);
        Assert.Equal(0, subscriber.ExceptionHookCount);
    }

    [Fact]
    public async Task HandleAsync_can_use_a_distributed_transaction()
    {
        var unitOfWork = new FakeUnitOfWork();
        var subscriber = new FakeEventSubscriber(new FakeMessageTracker(true), unitOfWork)
        {
            Distributed = true
        };

        await subscriber.HandleAsync(new FakeEvent { Id = 1007 });

        Assert.True(unitOfWork.LastDistributed);
    }

    [Fact]
    public async Task HandleAsync_when_core_handler_throws_rolls_back_and_calls_exception_hook()
    {
        var tracker = new FakeMessageTracker(true);
        var unitOfWork = new FakeUnitOfWork();
        var subscriber = new FakeEventSubscriber(tracker, unitOfWork)
        {
            ThrowOnCoreHandle = true
        };
        var eventDto = new FakeEvent { Id = 1003 };

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => subscriber.HandleAsync(eventDto));

        Assert.Equal("fake-tracker-1003", exception.Message);
        Assert.Equal(1, unitOfWork.BeginCount);
        Assert.Equal(1, unitOfWork.RollbackAsyncCount);
        Assert.Equal(0, unitOfWork.CommitAsyncCount);
        Assert.Equal(1, subscriber.CoreHandleCount);
        Assert.Equal(0, subscriber.BeforeCommitHookCount);
        Assert.Equal(1, subscriber.ExceptionHookCount);
    }

    [Fact]
    public async Task Begin_failure_does_not_roll_back_and_is_reported_to_exception_hook()
    {
        var unit = new FakeUnitOfWork { ThrowOnBegin = true };
        var subscriber = new FakeEventSubscriber(new FakeMessageTracker(true), unit);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => subscriber.HandleAsync(new FakeEvent { Id = 1004 }));
        Assert.Equal("begin failed", error.InnerException!.Message);
        Assert.Equal(0, unit.RollbackAsyncCount);
        Assert.Equal(1, subscriber.ExceptionHookCount);
    }

    [Fact]
    public async Task Duplicate_hook_failure_does_not_roll_back_twice()
    {
        var unit = new FakeUnitOfWork();
        var subscriber = new FakeEventSubscriber(new FakeMessageTracker(false), unit) { ThrowOnDuplicate = true };
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => subscriber.HandleAsync(new FakeEvent { Id = 1005 }));
        Assert.Equal("duplicate failed", error.InnerException!.Message);
        Assert.Equal(1, unit.RollbackAsyncCount);
    }

    [Fact]
    public async Task Core_and_rollback_failures_are_both_preserved()
    {
        var unit = new FakeUnitOfWork { ThrowOnRollback = true };
        var subscriber = new FakeEventSubscriber(new FakeMessageTracker(true), unit) { ThrowOnCoreHandle = true };
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => subscriber.HandleAsync(new FakeEvent { Id = 1006 }));
        var aggregate = Assert.IsType<AggregateException>(error.InnerException);
        Assert.Equal("boom", aggregate.InnerExceptions[0].Message);
        Assert.Equal("rollback failed", aggregate.InnerExceptions[1].Message);
        Assert.Equal(1, subscriber.ExceptionHookCount);
    }

    private sealed class FakeEventSubscriber(FakeMessageTracker tracker, FakeUnitOfWork unitOfWork)
        : AbstractEventSubscriber<FakeEvent, FakeTrackerEntry>(tracker, unitOfWork)
    {
        protected override string TrackerName => "fake-tracker";

        public bool Distributed { get; init; }

        public bool ThrowOnCoreHandle { get; init; }

        public bool ThrowOnDuplicate { get; init; }

        public int CoreHandleCount { get; private set; }

        public int DuplicateHookCount { get; private set; }

        public int BeforeCommitHookCount { get; private set; }

        public int ExceptionHookCount { get; private set; }

        public override Task HandleAsync(FakeEvent eventDto)
            => ExecuteInTransactionAsync(eventDto, Distributed);

        protected override Task HandleCoreAsync(FakeEvent eventDto)
        {
            CoreHandleCount++;

            if (ThrowOnCoreHandle)
            {
                throw new InvalidOperationException("boom");
            }

            return Task.CompletedTask;
        }

        protected override Task OnDuplicateAsync(FakeEvent eventDto)
        {
            DuplicateHookCount++;
            if (ThrowOnDuplicate)
            {
                throw new InvalidOperationException("duplicate failed");
            }
            return Task.CompletedTask;
        }

        protected override Task OnBeforeCommitAsync(FakeEvent eventDto)
        {
            BeforeCommitHookCount++;
            return Task.CompletedTask;
        }

        protected override Task OnExceptionAsync(FakeEvent eventDto, Exception exception)
        {
            ExceptionHookCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeMessageTracker(bool shouldAcquire) : IMessageTracker<FakeTrackerEntry>
    {
        public TrackerKind Kind => TrackerKind.Db;

        public Task<bool> TryAcquireAsync(long eventId, string trackerName) => Task.FromResult(shouldAcquire);

        public Task<bool> TryAcquireAsync(IEvent eventModel) => Task.FromResult(shouldAcquire);
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public bool HasActiveTransaction { get; private set; }

        public int BeginCount { get; private set; }

        public int RollbackAsyncCount { get; private set; }

        public int CommitAsyncCount { get; private set; }

        public bool LastDistributed { get; private set; }

        public bool ThrowOnBegin { get; init; }

        public bool ThrowOnRollback { get; init; }

        public void BeginTransaction(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, bool distributed = false)
        {
            if (ThrowOnBegin)
            {
                throw new InvalidOperationException("begin failed");
            }
            BeginCount++;
            LastDistributed = distributed;
            HasActiveTransaction = true;
        }

        public void Rollback()
        {
            HasActiveTransaction = false;
        }

        public void Commit()
        {
            HasActiveTransaction = false;
        }

        public Task RollbackAsync(CancellationToken cancellationToken = default)
        {
            RollbackAsyncCount++;
            if (ThrowOnRollback)
            {
                throw new InvalidOperationException("rollback failed");
            }
            HasActiveTransaction = false;
            return Task.CompletedTask;
        }

        public Task CommitAsync(CancellationToken cancellationToken = default)
        {
            CommitAsyncCount++;
            HasActiveTransaction = false;
            return Task.CompletedTask;
        }

        public void Dispose()
        {
        }
    }

    private sealed class FakeTrackerEntry;

    private sealed class FakeEvent : BaseEvent;
}
