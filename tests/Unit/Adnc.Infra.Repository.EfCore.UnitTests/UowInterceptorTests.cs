using System.Data;
using Adnc.Infra.Repository;
using Adnc.Shared.Application.Contracts.Attributes;
using Adnc.Shared.Application.Interceptors;
using Castle.DynamicProxy;

namespace Adnc.Infra.Repository.EfCore.UnitTests;

public sealed class UowInterceptorTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Begin_failure_preserves_exception_and_does_not_rollback_external_transaction(int method)
    {
        var unit = new FailingUnitOfWork { FailBegin = true, HasActiveTransaction = true };
        var service = CreateProxy(unit);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => InvokeAsync(service, method));
        Assert.Equal("begin failed", error.Message);
        Assert.Equal(0, unit.RollbackCount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Business_and_rollback_failures_are_both_preserved(int method)
    {
        var unit = new FailingUnitOfWork { FailRollback = true };
        var service = CreateProxy(unit);
        var error = await Assert.ThrowsAsync<AggregateException>(() => InvokeAsync(service, method));
        Assert.Equal("business failed", error.InnerExceptions[0].Message);
        Assert.Equal("rollback failed", error.InnerExceptions[1].Message);
        Assert.Equal(1, unit.RollbackCount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Commit_failure_rolls_back_active_owned_transaction(int method)
    {
        var unit = new FailingUnitOfWork { FailCommit = true };
        var service = new ProxyGenerator().CreateInterfaceProxyWithTarget<IInterceptedService>(
            new SuccessfulService(), new UowInterceptor(new UowAsyncInterceptor(unit)));
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => InvokeAsync(service, method));
        Assert.Equal("commit failed", error.Message);
        Assert.Equal(1, unit.RollbackCount);
    }

    private static IInterceptedService CreateProxy(IUnitOfWork unit)
        => new ProxyGenerator().CreateInterfaceProxyWithTarget<IInterceptedService>(
            new InterceptedService(), new UowInterceptor(new UowAsyncInterceptor(unit)));

    private static async Task InvokeAsync(IInterceptedService service, int method)
    {
        if (method == 0)
        {
            service.Run();
        }
        else if (method == 1)
        {
            await service.RunAsync();
        }
        else
        {
            await service.RunWithResultAsync();
        }
    }

    public interface IInterceptedService
    {
        [UnitOfWork] void Run();
        [UnitOfWork] Task RunAsync();
        [UnitOfWork] Task<int> RunWithResultAsync();
    }

    public sealed class InterceptedService : IInterceptedService
    {
        public void Run() => throw new InvalidOperationException("business failed");
        public Task RunAsync() => Task.FromException(new InvalidOperationException("business failed"));
        public Task<int> RunWithResultAsync() => Task.FromException<int>(new InvalidOperationException("business failed"));
    }

    public sealed class SuccessfulService : IInterceptedService
    {
        public void Run() { }
        public Task RunAsync() => Task.CompletedTask;
        public Task<int> RunWithResultAsync() => Task.FromResult(1);
    }

    private sealed class FailingUnitOfWork : IUnitOfWork
    {
        public bool HasActiveTransaction { get; set; }
        public bool FailBegin { get; init; }
        public bool FailRollback { get; init; }
        public bool FailCommit { get; init; }
        public int RollbackCount { get; private set; }

        public void BeginTransaction(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, bool distributed = false)
        {
            if (FailBegin) throw new InvalidOperationException("begin failed");
            HasActiveTransaction = true;
        }
        public void Rollback()
        {
            RollbackCount++;
            if (FailRollback) throw new InvalidOperationException("rollback failed");
            HasActiveTransaction = false;
        }
        public Task RollbackAsync(CancellationToken cancellationToken = default)
        {
            Rollback();
            return Task.CompletedTask;
        }
        public void Commit()
        {
            if (FailCommit) throw new InvalidOperationException("commit failed");
            HasActiveTransaction = false;
        }
        public Task CommitAsync(CancellationToken cancellationToken = default)
        {
            Commit();
            return Task.CompletedTask;
        }
        public void Dispose() { }
    }
}
