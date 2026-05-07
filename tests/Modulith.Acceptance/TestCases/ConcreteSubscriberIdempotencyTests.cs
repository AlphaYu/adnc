using System.Data;
using System.Linq.Expressions;
using Adnc.Infra.EventBus;
using Adnc.Infra.EventBus.Tracker;
using Adnc.Infra.Repository;
using Adnc.Modulith.Catalog.Application.Subscribers;
using Adnc.Modulith.Catalog.Repository.Entities;
using Adnc.Modulith.Customer.Repository.Entities;
using Adnc.Modulith.Customer.Application.Contracts.Events;
using Adnc.Modulith.Ordering.Application.Subscribers;
using Adnc.Modulith.Ordering.Repository.Entities;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.Extensions.Logging.Abstractions;
using CustomerEntity = Adnc.Modulith.Customer.Repository.Entities.Customer;
using CustomerOrderSubmittedEventSubscriber = Adnc.Modulith.Customer.Application.Subscribers.OrderSubmittedEventSubscriber;

namespace Adnc.Modulith.AcceptanceTests.TestCases;

public sealed class ConcreteSubscriberIdempotencyTests
{
    [Fact]
    public async Task CustomerBalanceDebited_subscriber_ignores_duplicate_message_before_touching_order_state()
    {
        var tracker = new FixedMessageTracker<Adnc.Modulith.Ordering.Repository.Entities.EventTracker>(false);
        var unitOfWork = new FakeUnitOfWork();
        var order = new Order { Id = 1001, CustomerId = 2001, TotalAmount = 88m };
        var orderRepo = new TrackingEfRepository<Order>(order);
        var publisher = new RecordingEventPublisher();
        var subscriber = new CustomerBalanceDebitedEventSubscriber(
            tracker,
            unitOfWork,
            orderRepo,
            publisher,
            NullLogger<CustomerBalanceDebitedEventSubscriber>.Instance);

        await subscriber.HandleAsync(new CustomerBalanceDebitedEvent
        {
            Id = 3001,
            OrderId = order.Id,
            CustomerId = order.CustomerId,
            Amount = order.TotalAmount
        });

        Assert.False(order.CustomerConfirmed);
        Assert.Equal(OrderStatuses.Submitted, order.Status);
        Assert.Equal(0, orderRepo.FetchCount);
        Assert.Equal(0, orderRepo.UpdateCount);
        Assert.Empty(publisher.PublishedEvents);
        Assert.Equal(1, unitOfWork.BeginCount);
        Assert.Equal(1, unitOfWork.RollbackAsyncCount);
        Assert.Equal(0, unitOfWork.CommitAsyncCount);
    }

    [Fact]
    public async Task CatalogOrderSubmitted_subscriber_ignores_duplicate_message_before_touching_stock()
    {
        var tracker = new FixedMessageTracker<Adnc.Modulith.Catalog.Repository.Entities.EventTracker>(false);
        var unitOfWork = new FakeUnitOfWork();
        var product = new Product { Id = 4001, Stock = 10, Price = 12.5m, Name = "p1" };
        var productRepo = new TrackingEfRepository<Product>(product);
        var publisher = new RecordingEventPublisher();
        var subscriber = new OrderSubmittedEventSubscriber(
            tracker,
            unitOfWork,
            productRepo,
            publisher,
            NullLogger<OrderSubmittedEventSubscriber>.Instance);

        await subscriber.HandleAsync(new Adnc.Modulith.Ordering.Application.Contracts.Events.OrderSubmittedEvent
        {
            Id = 5001,
            OrderId = 6001,
            ProductId = product.Id,
            Quantity = 2,
            UnitPrice = product.Price,
            TotalAmount = 25m
        });

        Assert.Equal(10, product.Stock);
        Assert.Equal(0, productRepo.FetchCount);
        Assert.Equal(0, productRepo.UpdateCount);
        Assert.Empty(publisher.PublishedEvents);
        Assert.Equal(1, unitOfWork.BeginCount);
        Assert.Equal(1, unitOfWork.RollbackAsyncCount);
        Assert.Equal(0, unitOfWork.CommitAsyncCount);
    }

    [Fact]
    public async Task CustomerOrderSubmitted_subscriber_ignores_duplicate_message_before_touching_balance_and_transaction_log()
    {
        var tracker = new FixedMessageTracker<Adnc.Modulith.Customer.Repository.Entities.EventTracker>(false);
        var unitOfWork = new FakeUnitOfWork();
        var customer = new CustomerEntity { Id = 7001, Account = "alice", Balance = 120m };
        var customerRepo = new TrackingEfRepository<CustomerEntity>(customer);
        var transactionLogRepo = new TrackingEfRepository<TransactionLog>(new TransactionLog());
        var publisher = new RecordingEventPublisher();
        var subscriber = new CustomerOrderSubmittedEventSubscriber(
            tracker,
            unitOfWork,
            customerRepo,
            transactionLogRepo,
            publisher,
            NullLogger<CustomerOrderSubmittedEventSubscriber>.Instance);

        await subscriber.HandleAsync(new Adnc.Modulith.Ordering.Application.Contracts.Events.OrderSubmittedEvent
        {
            Id = 8001,
            OrderId = 9001,
            CustomerId = customer.Id,
            TotalAmount = 80m
        });

        Assert.Equal(120m, customer.Balance);
        Assert.Equal(0, customerRepo.FetchCount);
        Assert.Equal(0, customerRepo.UpdateCount);
        Assert.Equal(0, transactionLogRepo.InsertCount);
        Assert.Empty(publisher.PublishedEvents);
        Assert.Equal(1, unitOfWork.BeginCount);
        Assert.Equal(1, unitOfWork.RollbackAsyncCount);
        Assert.Equal(0, unitOfWork.CommitAsyncCount);
    }

    private sealed class FixedMessageTracker<TTracker>(bool shouldAcquire) : IMessageTracker<TTracker>
        where TTracker : class, new()
    {
        public TrackerKind Kind => TrackerKind.Db;

        public Task<bool> TryAcquireAsync(long eventId, string trackerName) => Task.FromResult(shouldAcquire);

        public Task<bool> TryAcquireAsync(IEvent eventModel) => Task.FromResult(shouldAcquire);
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public bool IsStartingUow => BeginCount > 0;

        public int BeginCount { get; private set; }
        public int RollbackAsyncCount { get; private set; }
        public int CommitAsyncCount { get; private set; }

        public void BeginTransaction(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, bool distributed = false)
            => BeginCount++;

        public void Rollback()
        {
        }

        public void Commit()
        {
        }

        public Task RollbackAsync(CancellationToken cancellationToken = default)
        {
            RollbackAsyncCount++;
            return Task.CompletedTask;
        }

        public Task CommitAsync(CancellationToken cancellationToken = default)
        {
            CommitAsyncCount++;
            return Task.CompletedTask;
        }

        public void Dispose()
        {
        }
    }

    private sealed class RecordingEventPublisher : IEventPublisher
    {
        public List<object> PublishedEvents { get; } = [];

        public Task PublishAsync<T>(T contentObj, string? callbackName = null, CancellationToken cancellationToken = default) where T : class
        {
            PublishedEvents.Add(contentObj);
            return Task.CompletedTask;
        }

        public Task PublishAsync<T>(T contentObj, IDictionary<string, string?> headers, CancellationToken cancellationToken = default) where T : class
        {
            PublishedEvents.Add(contentObj);
            return Task.CompletedTask;
        }

        public void Publish<T>(T contentObj, string? callbackName = null) where T : class
            => PublishedEvents.Add(contentObj);

        public void Publish<T>(T contentObj, IDictionary<string, string?> headers) where T : class
            => PublishedEvents.Add(contentObj);

        public Task PublishDelayAsync<T>(TimeSpan delayTime, T? contentObj, IDictionary<string, string?> headers, CancellationToken cancellationToken = default)
        {
            if (contentObj is not null)
                PublishedEvents.Add(contentObj);
            return Task.CompletedTask;
        }

        public Task PublishDelayAsync<T>(TimeSpan delayTime, T? contentObj, string? callbackName = null, CancellationToken cancellationToken = default)
        {
            if (contentObj is not null)
                PublishedEvents.Add(contentObj);
            return Task.CompletedTask;
        }

        public void PublishDelay<T>(TimeSpan delayTime, T? contentObj, IDictionary<string, string?> headers)
        {
            if (contentObj is not null)
                PublishedEvents.Add(contentObj);
        }

        public void PublishDelay<T>(TimeSpan delayTime, T? contentObj, string? callbackName = null)
        {
            if (contentObj is not null)
                PublishedEvents.Add(contentObj);
        }

        public Task PublishAsync<T>(string name, T? contentObj, string? callbackName = null, CancellationToken cancellationToken = default)
        {
            if (contentObj is not null)
                PublishedEvents.Add(contentObj);
            return Task.CompletedTask;
        }

        public Task PublishAsync<T>(string name, T? contentObj, IDictionary<string, string?> headers, CancellationToken cancellationToken = default)
        {
            if (contentObj is not null)
                PublishedEvents.Add(contentObj);
            return Task.CompletedTask;
        }

        public void Publish<T>(string name, T? contentObj, string? callbackName = null)
        {
            if (contentObj is not null)
                PublishedEvents.Add(contentObj);
        }

        public void Publish<T>(string name, T? contentObj, IDictionary<string, string?> headers)
        {
            if (contentObj is not null)
                PublishedEvents.Add(contentObj);
        }

        public Task PublishDelayAsync<T>(TimeSpan delayTime, string name, T? contentObj, IDictionary<string, string?> headers, CancellationToken cancellationToken = default)
        {
            if (contentObj is not null)
                PublishedEvents.Add(contentObj);
            return Task.CompletedTask;
        }

        public Task PublishDelayAsync<T>(TimeSpan delayTime, string name, T? contentObj, string? callbackName = null, CancellationToken cancellationToken = default)
        {
            if (contentObj is not null)
                PublishedEvents.Add(contentObj);
            return Task.CompletedTask;
        }

        public void PublishDelay<T>(TimeSpan delayTime, string name, T? contentObj, IDictionary<string, string?> headers)
        {
            if (contentObj is not null)
                PublishedEvents.Add(contentObj);
        }

        public void PublishDelay<T>(TimeSpan delayTime, string name, T? contentObj, string? callbackName = null)
        {
            if (contentObj is not null)
                PublishedEvents.Add(contentObj);
        }
    }

    private sealed class TrackingEfRepository<TEntity>(TEntity entity) : IEfRepository<TEntity>
        where TEntity : EfEntity
    {
        public int FetchCount { get; private set; }
        public int UpdateCount { get; private set; }
        public int InsertCount { get; private set; }

        public IAdoQuerierRepository AdoQuerier => throw new NotSupportedException();
        public IDbTransaction? CurrentDbTransaction => null;

        public Task<int> ExecuteSqlInterpolatedAsync(FormattableString sql, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int> ExecuteSqlRawAsync(string sql, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public IQueryable<TEntity> GetAll(bool writeDb = false, bool noTracking = true) => new[] { entity }.AsQueryable();
        public IQueryable<TrdEntity> GetAll<TrdEntity>(bool writeDb = false, bool noTracking = true) where TrdEntity : EfEntity => throw new NotSupportedException();

        public Task<TEntity?> FetchAsync(Expression<Func<TEntity, bool>> whereExpression, Expression<Func<TEntity, dynamic>>? navigationPropertyPath = null, Expression<Func<TEntity, object>>? orderByExpression = null, bool ascending = false, bool writeDb = false, bool noTracking = true, CancellationToken cancellationToken = default)
        {
            FetchCount++;
            return Task.FromResult<TEntity?>(entity);
        }

        public Task<TResult?> FetchAsync<TResult>(Expression<Func<TEntity, TResult>> selector, Expression<Func<TEntity, bool>> whereExpression, Expression<Func<TEntity, object>>? orderByExpression = null, bool ascending = false, bool writeDb = false, bool noTracking = true, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<int> ExecuteUpdateAsync(Expression<Func<TEntity, bool>> whereExpression, Expression<Func<SetPropertyCalls<TEntity>, SetPropertyCalls<TEntity>>> setPropertyCalls, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<int> UpdateRangeAsync(Dictionary<long, List<(string propertyName, dynamic propertyValue)>> propertyNameAndValues, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<int> DeleteAsync(long keyValue, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int> ExecuteDeleteAsync(Expression<Func<TEntity, bool>> whereExpression, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int> InsertAsync(TEntity entity, CancellationToken cancellationToken = default)
        {
            InsertCount++;
            return Task.FromResult(1);
        }
        public Task<int> InsertRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<int> UpdateAsync(TEntity entity, CancellationToken cancellationToken = default)
        {
            UpdateCount++;
            return Task.FromResult(1);
        }

        public Task<int> UpdateRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> AnyAsync(Expression<Func<TEntity, bool>> whereExpression, bool writeDb = false, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int> CountAsync(Expression<Func<TEntity, bool>> whereExpression, bool writeDb = false, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public IQueryable<TEntity> Where(Expression<Func<TEntity, bool>> expression, bool writeDb = false, bool noTracking = true) => new[] { entity }.AsQueryable();
    }

}
