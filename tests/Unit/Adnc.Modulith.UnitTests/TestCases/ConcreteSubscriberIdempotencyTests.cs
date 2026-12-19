using System.Data;
using System.Linq.Expressions;
using Adnc.Infra.EventBus;
using Adnc.Infra.EventBus.Tracker;
using Adnc.Infra.Repository;
using Adnc.Infra.Repository.EfCore;
using Adnc.Modulith.Catalog.Application.Contracts.Events;
using Adnc.Modulith.Catalog.Application.Subscribers;
using Adnc.Modulith.Catalog.Repository.Entities;
using Adnc.Modulith.Customer.Repository.Entities;
using Adnc.Modulith.Customer.Application.Contracts.Events;
using Adnc.Modulith.Ordering.Application.Subscribers;
using Adnc.Modulith.Ordering.Repository;
using Adnc.Modulith.Ordering.Repository.Entities;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.Extensions.Logging.Abstractions;
using CustomerEntity = Adnc.Modulith.Customer.Repository.Entities.Customer;
using CustomerBalanceRefundRequestedEventSubscriber = Adnc.Modulith.Customer.Application.Subscribers.CustomerBalanceRefundRequestedEventSubscriber;
using CustomerOrderSubmittedEventSubscriber = Adnc.Modulith.Customer.Application.Subscribers.OrderSubmittedEventSubscriber;
using YitterIdGenerater = Adnc.Infra.IdGenerater.Yitter.IdGenerater;

namespace Adnc.Modulith.UnitTests.TestCases;

public sealed class ConcreteSubscriberIdempotencyTests
{
    static ConcreteSubscriberIdempotencyTests()
    {
        if (YitterIdGenerater.CurrentWorkerId < 0)
        {
            YitterIdGenerater.SetWorkerId(1);
        }
    }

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

    [Fact]
    public async Task CustomerBalanceRefundRequested_subscriber_ignores_duplicate_message_before_touching_balance_and_transaction_log()
    {
        var tracker = new FixedMessageTracker<Adnc.Modulith.Customer.Repository.Entities.EventTracker>(false);
        var unitOfWork = new FakeUnitOfWork();
        var customer = new CustomerEntity { Id = 7101, Account = "alice", Balance = 120m };
        var customerRepo = new TrackingEfRepository<CustomerEntity>(customer);
        var transactionLogRepo = new TrackingEfRepository<TransactionLog>(new TransactionLog());
        var refundOperationRepo = new TrackingEfRepository<RefundOperation>(new RefundOperation());
        var publisher = new RecordingEventPublisher();
        var subscriber = new CustomerBalanceRefundRequestedEventSubscriber(
            tracker,
            unitOfWork,
            customerRepo,
            transactionLogRepo,
            refundOperationRepo,
            publisher,
            NullLogger<CustomerBalanceRefundRequestedEventSubscriber>.Instance);

        await subscriber.HandleAsync(new CustomerBalanceRefundRequestedEvent
        {
            Id = 8101,
            OrderId = 9101,
            CustomerId = customer.Id,
            Amount = 80m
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

    [Fact]
    public async Task CustomerBalanceRefundRequested_subscriber_refunds_balance_records_transaction_log_and_publishes_refunded_event()
    {
        var tracker = new FixedMessageTracker<Adnc.Modulith.Customer.Repository.Entities.EventTracker>(true);
        var unitOfWork = new FakeUnitOfWork();
        var customer = new CustomerEntity { Id = 7102, Account = "alice", Balance = 120m };
        var customerRepo = new TrackingEfRepository<CustomerEntity>(customer);
        var transactionLogRepo = new TrackingEfRepository<TransactionLog>(new TransactionLog());
        var refundOperationRepo = new TrackingEfRepository<RefundOperation>(new RefundOperation(), [1]);
        var publisher = new RecordingEventPublisher();
        var subscriber = new CustomerBalanceRefundRequestedEventSubscriber(
            tracker,
            unitOfWork,
            customerRepo,
            transactionLogRepo,
            refundOperationRepo,
            publisher,
            NullLogger<CustomerBalanceRefundRequestedEventSubscriber>.Instance);

        await subscriber.HandleAsync(new CustomerBalanceRefundRequestedEvent
        {
            Id = 8102,
            OrderId = 9102,
            CustomerId = customer.Id,
            Amount = 35m
        });

        var transactionLog = Assert.Single(transactionLogRepo.InsertedEntities);
        var refundedEvent = Assert.IsType<CustomerBalanceRefundedEvent>(Assert.Single(publisher.PublishedEvents));

        Assert.Equal(155m, customer.Balance);
        Assert.Equal(1, customerRepo.FetchCount);
        Assert.Equal(1, customerRepo.UpdateCount);
        Assert.Equal(1, transactionLogRepo.InsertCount);
        Assert.Equal(customer.Id, transactionLog.CustomerId);
        Assert.Equal(customer.Account, transactionLog.Account);
        Assert.Equal(120m, transactionLog.ChangingAmount);
        Assert.Equal(35m, transactionLog.Amount);
        Assert.Equal(155m, transactionLog.ChangedAmount);
        Assert.Equal("refund:9102", transactionLog.Remark);
        Assert.Equal(9102, refundedEvent.OrderId);
        Assert.Equal(customer.Id, refundedEvent.CustomerId);
        Assert.Equal(35m, refundedEvent.Amount);
        Assert.Equal(1, unitOfWork.BeginCount);
        Assert.Equal(0, unitOfWork.RollbackAsyncCount);
        Assert.Equal(1, unitOfWork.CommitAsyncCount);
    }

    [Fact]
    public async Task CustomerBalanceRefundRequested_subscriber_applies_refund_once_for_different_event_ids_of_the_same_order()
    {
        var tracker = new FixedMessageTracker<Adnc.Modulith.Customer.Repository.Entities.EventTracker>(true);
        var unitOfWork = new FakeUnitOfWork();
        var customer = new CustomerEntity { Id = 7103, Account = "alice", Balance = 120m };
        var customerRepo = new TrackingEfRepository<CustomerEntity>(customer);
        var transactionLogRepo = new TrackingEfRepository<TransactionLog>(new TransactionLog());
        var refundOperationRepo = new TrackingEfRepository<RefundOperation>(new RefundOperation(), [1, 0]);
        var publisher = new RecordingEventPublisher();
        var subscriber = new CustomerBalanceRefundRequestedEventSubscriber(
            tracker,
            unitOfWork,
            customerRepo,
            transactionLogRepo,
            refundOperationRepo,
            publisher,
            NullLogger<CustomerBalanceRefundRequestedEventSubscriber>.Instance);

        await subscriber.HandleAsync(new CustomerBalanceRefundRequestedEvent
        {
            Id = 8103,
            OrderId = 9103,
            CustomerId = customer.Id,
            Amount = 35m
        });
        await subscriber.HandleAsync(new CustomerBalanceRefundRequestedEvent
        {
            Id = 8104,
            OrderId = 9103,
            CustomerId = customer.Id,
            Amount = 35m
        });

        Assert.Equal(155m, customer.Balance);
        Assert.Equal(1, customerRepo.UpdateCount);
        Assert.Equal(1, transactionLogRepo.InsertCount);
        Assert.Equal(2, refundOperationRepo.SqlCommandCount);
        Assert.Single(publisher.PublishedEvents);
        Assert.Equal(2, unitOfWork.CommitAsyncCount);
    }

    [Fact]
    public async Task ProductStockRestoreRequested_subscriber_ignores_duplicate_message_before_touching_stock()
    {
        var tracker = new FixedMessageTracker<Adnc.Modulith.Catalog.Repository.Entities.EventTracker>(false);
        var unitOfWork = new FakeUnitOfWork();
        var product = new Product { Id = 7201, Stock = 10, Price = 12.5m, Name = "p1" };
        var productRepo = new TrackingEfRepository<Product>(product);
        var stockRestoreOperationRepo = new TrackingEfRepository<StockRestoreOperation>(new StockRestoreOperation());
        var publisher = new RecordingEventPublisher();
        var subscriber = new ProductStockRestoreRequestedEventSubscriber(
            tracker,
            unitOfWork,
            productRepo,
            stockRestoreOperationRepo,
            publisher,
            NullLogger<ProductStockRestoreRequestedEventSubscriber>.Instance);

        await subscriber.HandleAsync(new ProductStockRestoreRequestedEvent
        {
            Id = 8201,
            OrderId = 9201,
            ProductId = product.Id,
            Quantity = 3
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
    public async Task ProductStockRestoreRequested_subscriber_restores_stock_and_publishes_restored_event()
    {
        var tracker = new FixedMessageTracker<Adnc.Modulith.Catalog.Repository.Entities.EventTracker>(true);
        var unitOfWork = new FakeUnitOfWork();
        var product = new Product { Id = 7202, Stock = 10, Price = 12.5m, Name = "p1" };
        var productRepo = new TrackingEfRepository<Product>(product);
        var stockRestoreOperationRepo = new TrackingEfRepository<StockRestoreOperation>(new StockRestoreOperation(), [1]);
        var publisher = new RecordingEventPublisher();
        var subscriber = new ProductStockRestoreRequestedEventSubscriber(
            tracker,
            unitOfWork,
            productRepo,
            stockRestoreOperationRepo,
            publisher,
            NullLogger<ProductStockRestoreRequestedEventSubscriber>.Instance);

        await subscriber.HandleAsync(new ProductStockRestoreRequestedEvent
        {
            Id = 8202,
            OrderId = 9202,
            ProductId = product.Id,
            Quantity = 3
        });

        var restoredEvent = Assert.IsType<ProductStockRestoredEvent>(Assert.Single(publisher.PublishedEvents));

        Assert.Equal(13, product.Stock);
        Assert.Equal(1, productRepo.FetchCount);
        Assert.Equal(1, productRepo.UpdateCount);
        Assert.Equal(9202, restoredEvent.OrderId);
        Assert.Equal(product.Id, restoredEvent.ProductId);
        Assert.Equal(3, restoredEvent.Quantity);
        Assert.Equal(1, unitOfWork.BeginCount);
        Assert.Equal(0, unitOfWork.RollbackAsyncCount);
        Assert.Equal(1, unitOfWork.CommitAsyncCount);
    }

    [Fact]
    public async Task ProductStockRestoreRequested_subscriber_applies_restore_once_for_different_event_ids_of_the_same_order()
    {
        var tracker = new FixedMessageTracker<Adnc.Modulith.Catalog.Repository.Entities.EventTracker>(true);
        var unitOfWork = new FakeUnitOfWork();
        var product = new Product { Id = 7203, Stock = 10, Price = 12.5m, Name = "p1" };
        var productRepo = new TrackingEfRepository<Product>(product);
        var stockRestoreOperationRepo = new TrackingEfRepository<StockRestoreOperation>(new StockRestoreOperation(), [1, 0]);
        var publisher = new RecordingEventPublisher();
        var subscriber = new ProductStockRestoreRequestedEventSubscriber(
            tracker,
            unitOfWork,
            productRepo,
            stockRestoreOperationRepo,
            publisher,
            NullLogger<ProductStockRestoreRequestedEventSubscriber>.Instance);

        await subscriber.HandleAsync(new ProductStockRestoreRequestedEvent
        {
            Id = 8203,
            OrderId = 9203,
            ProductId = product.Id,
            Quantity = 3
        });
        await subscriber.HandleAsync(new ProductStockRestoreRequestedEvent
        {
            Id = 8204,
            OrderId = 9203,
            ProductId = product.Id,
            Quantity = 3
        });

        Assert.Equal(13, product.Stock);
        Assert.Equal(1, productRepo.UpdateCount);
        Assert.Equal(2, stockRestoreOperationRepo.SqlCommandCount);
        Assert.Single(publisher.PublishedEvents);
        Assert.Equal(2, unitOfWork.CommitAsyncCount);
    }

    [Fact]
    public async Task ProductStockDeducted_subscriber_ignores_duplicate_message_before_touching_order_state()
    {
        var tracker = new FixedMessageTracker<Adnc.Modulith.Ordering.Repository.Entities.EventTracker>(false);
        var unitOfWork = new FakeUnitOfWork();
        var order = new Order { Id = 7301, CustomerId = 2301, ProductId = 3301, Quantity = 2, TotalAmount = 88m };
        var orderRepo = new TrackingEfRepository<Order>(order);
        var publisher = new RecordingEventPublisher();
        var subscriber = new ProductStockDeductedEventSubscriber(
            tracker,
            unitOfWork,
            orderRepo,
            publisher,
            NullLogger<ProductStockDeductedEventSubscriber>.Instance);

        await subscriber.HandleAsync(new ProductStockDeductedEvent
        {
            Id = 8301,
            OrderId = order.Id,
            ProductId = order.ProductId,
            Quantity = order.Quantity
        });

        Assert.False(order.CatalogConfirmed);
        Assert.False(order.CatalogCompensationRequested);
        Assert.Equal(OrderStatuses.Submitted, order.Status);
        Assert.Equal(0, orderRepo.FetchCount);
        Assert.Equal(0, orderRepo.UpdateCount);
        Assert.Empty(publisher.PublishedEvents);
        Assert.Equal(1, unitOfWork.BeginCount);
        Assert.Equal(1, unitOfWork.RollbackAsyncCount);
        Assert.Equal(0, unitOfWork.CommitAsyncCount);
    }

    [Fact]
    public async Task ProductStockDeducted_subscriber_requests_stock_restore_when_customer_already_failed()
    {
        var tracker = new FixedMessageTracker<Adnc.Modulith.Ordering.Repository.Entities.EventTracker>(true);
        var unitOfWork = new FakeUnitOfWork();
        var order = new Order
        {
            Id = 7302,
            CustomerId = 2302,
            ProductId = 3302,
            Quantity = 2,
            TotalAmount = 88m,
            CustomerFailed = true
        };
        var orderRepo = new TrackingEfRepository<Order>(order);
        var publisher = new RecordingEventPublisher();
        var subscriber = new ProductStockDeductedEventSubscriber(
            tracker,
            unitOfWork,
            orderRepo,
            publisher,
            NullLogger<ProductStockDeductedEventSubscriber>.Instance);

        await subscriber.HandleAsync(new ProductStockDeductedEvent
        {
            Id = 8302,
            OrderId = order.Id,
            ProductId = order.ProductId,
            Quantity = order.Quantity
        });

        var restoreRequestedEvent = Assert.IsType<ProductStockRestoreRequestedEvent>(Assert.Single(publisher.PublishedEvents));

        Assert.True(order.CatalogConfirmed);
        Assert.True(order.CatalogCompensationRequested);
        Assert.Equal(OrderStatuses.Compensating, order.Status);
        Assert.Equal(1, orderRepo.FetchCount);
        Assert.Equal(1, orderRepo.UpdateCount);
        Assert.Equal(order.Id, restoreRequestedEvent.OrderId);
        Assert.Equal(order.ProductId, restoreRequestedEvent.ProductId);
        Assert.Equal(order.Quantity, restoreRequestedEvent.Quantity);
        Assert.Equal(1, unitOfWork.BeginCount);
        Assert.Equal(0, unitOfWork.RollbackAsyncCount);
        Assert.Equal(1, unitOfWork.CommitAsyncCount);
    }

    [Fact]
    public async Task ProductStockDeductFailed_subscriber_ignores_duplicate_message_before_touching_order_state()
    {
        var tracker = new FixedMessageTracker<Adnc.Modulith.Ordering.Repository.Entities.EventTracker>(false);
        var unitOfWork = new FakeUnitOfWork();
        var order = new Order { Id = 7303, CustomerId = 2303, ProductId = 3303, Quantity = 2, TotalAmount = 88m };
        var orderRepo = new TrackingEfRepository<Order>(order);
        var publisher = new RecordingEventPublisher();
        var subscriber = new ProductStockDeductFailedEventSubscriber(
            tracker,
            unitOfWork,
            orderRepo,
            publisher,
            NullLogger<ProductStockDeductFailedEventSubscriber>.Instance);

        await subscriber.HandleAsync(new ProductStockDeductFailedEvent
        {
            Id = 8303,
            OrderId = order.Id,
            ProductId = order.ProductId,
            Quantity = order.Quantity,
            Reason = "NoStock"
        });

        Assert.False(order.CatalogFailed);
        Assert.False(order.CustomerCompensationRequested);
        Assert.Equal(OrderStatuses.Submitted, order.Status);
        Assert.Equal(0, orderRepo.FetchCount);
        Assert.Equal(0, orderRepo.UpdateCount);
        Assert.Empty(publisher.PublishedEvents);
        Assert.Equal(1, unitOfWork.BeginCount);
        Assert.Equal(1, unitOfWork.RollbackAsyncCount);
        Assert.Equal(0, unitOfWork.CommitAsyncCount);
    }

    [Fact]
    public async Task ProductStockDeductFailed_subscriber_requests_customer_refund_when_customer_already_confirmed()
    {
        var tracker = new FixedMessageTracker<Adnc.Modulith.Ordering.Repository.Entities.EventTracker>(true);
        var unitOfWork = new FakeUnitOfWork();
        var order = new Order
        {
            Id = 7304,
            CustomerId = 2304,
            ProductId = 3304,
            Quantity = 2,
            TotalAmount = 88m,
            CustomerConfirmed = true
        };
        var orderRepo = new TrackingEfRepository<Order>(order);
        var publisher = new RecordingEventPublisher();
        var subscriber = new ProductStockDeductFailedEventSubscriber(
            tracker,
            unitOfWork,
            orderRepo,
            publisher,
            NullLogger<ProductStockDeductFailedEventSubscriber>.Instance);

        await subscriber.HandleAsync(new ProductStockDeductFailedEvent
        {
            Id = 8304,
            OrderId = order.Id,
            ProductId = order.ProductId,
            Quantity = order.Quantity,
            Reason = "NoStock"
        });

        var refundRequestedEvent = Assert.IsType<CustomerBalanceRefundRequestedEvent>(Assert.Single(publisher.PublishedEvents));

        Assert.True(order.CatalogFailed);
        Assert.True(order.CustomerCompensationRequested);
        Assert.Equal(OrderStatuses.Compensating, order.Status);
        Assert.Equal(1, orderRepo.FetchCount);
        Assert.Equal(1, orderRepo.UpdateCount);
        Assert.Equal(order.Id, refundRequestedEvent.OrderId);
        Assert.Equal(order.CustomerId, refundRequestedEvent.CustomerId);
        Assert.Equal(order.TotalAmount, refundRequestedEvent.Amount);
        Assert.Equal(1, unitOfWork.BeginCount);
        Assert.Equal(0, unitOfWork.RollbackAsyncCount);
        Assert.Equal(1, unitOfWork.CommitAsyncCount);
    }

    [Fact]
    public async Task CustomerBalanceDebited_subscriber_requests_customer_refund_when_catalog_already_failed()
    {
        var tracker = new FixedMessageTracker<Adnc.Modulith.Ordering.Repository.Entities.EventTracker>(true);
        var unitOfWork = new FakeUnitOfWork();
        var order = new Order
        {
            Id = 7309,
            CustomerId = 2309,
            TotalAmount = 88m,
            CatalogFailed = true
        };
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
            Id = 8309,
            OrderId = order.Id,
            CustomerId = order.CustomerId,
            Amount = order.TotalAmount
        });

        var refundRequestedEvent = Assert.IsType<CustomerBalanceRefundRequestedEvent>(Assert.Single(publisher.PublishedEvents));
        Assert.True(order.CustomerConfirmed);
        Assert.True(order.CustomerCompensationRequested);
        Assert.Equal(OrderStatuses.Compensating, order.Status);
        Assert.Equal(order.Id, refundRequestedEvent.OrderId);
        Assert.Equal(order.CustomerId, refundRequestedEvent.CustomerId);
        Assert.Equal(order.TotalAmount, refundRequestedEvent.Amount);
    }

    [Fact]
    public async Task CustomerBalanceDebitFailed_subscriber_requests_stock_restore_when_catalog_already_confirmed()
    {
        var tracker = new FixedMessageTracker<Adnc.Modulith.Ordering.Repository.Entities.EventTracker>(true);
        var unitOfWork = new FakeUnitOfWork();
        var order = new Order
        {
            Id = 7310,
            CustomerId = 2310,
            ProductId = 3310,
            Quantity = 2,
            TotalAmount = 88m,
            CatalogConfirmed = true
        };
        var orderRepo = new TrackingEfRepository<Order>(order);
        var publisher = new RecordingEventPublisher();
        var subscriber = new CustomerBalanceDebitFailedEventSubscriber(
            tracker,
            unitOfWork,
            orderRepo,
            publisher,
            NullLogger<CustomerBalanceDebitFailedEventSubscriber>.Instance);

        await subscriber.HandleAsync(new CustomerBalanceDebitFailedEvent
        {
            Id = 8310,
            OrderId = order.Id,
            CustomerId = order.CustomerId,
            Amount = order.TotalAmount,
            Reason = "InsufficientBalance"
        });

        var restoreRequestedEvent = Assert.IsType<ProductStockRestoreRequestedEvent>(Assert.Single(publisher.PublishedEvents));
        Assert.True(order.CustomerFailed);
        Assert.True(order.CatalogCompensationRequested);
        Assert.Equal(OrderStatuses.Compensating, order.Status);
        Assert.Equal(order.Id, restoreRequestedEvent.OrderId);
        Assert.Equal(order.ProductId, restoreRequestedEvent.ProductId);
        Assert.Equal(order.Quantity, restoreRequestedEvent.Quantity);
    }

    [Fact]
    public async Task Late_catalog_confirmation_does_not_regress_refund_compensation_or_republish_it()
    {
        var order = new Order
        {
            Id = 7311,
            CustomerId = 2311,
            ProductId = 3311,
            Quantity = 1,
            TotalAmount = 88m,
            CustomerConfirmed = true,
            CatalogFailed = true,
            CustomerCompensationRequested = true,
            Status = OrderStatuses.Compensating
        };
        var orderRepo = new TrackingEfRepository<Order>(order);
        var publisher = new RecordingEventPublisher();
        var stockSubscriber = new ProductStockDeductedEventSubscriber(
            new FixedMessageTracker<Adnc.Modulith.Ordering.Repository.Entities.EventTracker>(true),
            new FakeUnitOfWork(),
            orderRepo,
            publisher,
            NullLogger<ProductStockDeductedEventSubscriber>.Instance);

        await stockSubscriber.HandleAsync(new ProductStockDeductedEvent
        {
            Id = 8311,
            OrderId = order.Id,
            ProductId = order.ProductId,
            Quantity = order.Quantity
        });

        Assert.True(order.CatalogConfirmed);
        Assert.Equal(OrderStatuses.Compensating, order.Status);
        Assert.Empty(publisher.PublishedEvents);

        var refundSubscriber = new CustomerBalanceRefundedEventSubscriber(
            new FixedMessageTracker<Adnc.Modulith.Ordering.Repository.Entities.EventTracker>(true),
            new FakeUnitOfWork(),
            orderRepo,
            NullLogger<CustomerBalanceRefundedEventSubscriber>.Instance);
        await refundSubscriber.HandleAsync(new CustomerBalanceRefundedEvent
        {
            Id = 8312,
            OrderId = order.Id,
            CustomerId = order.CustomerId,
            Amount = order.TotalAmount
        });

        Assert.Equal(OrderStatuses.Compensated, order.Status);

        await stockSubscriber.HandleAsync(new ProductStockDeductedEvent
        {
            Id = 8313,
            OrderId = order.Id,
            ProductId = order.ProductId,
            Quantity = order.Quantity
        });

        Assert.Equal(OrderStatuses.Compensated, order.Status);
        Assert.Empty(publisher.PublishedEvents);
    }

    [Fact]
    public async Task CustomerBalanceRefunded_subscriber_ignores_duplicate_message_before_touching_order_state()
    {
        var tracker = new FixedMessageTracker<Adnc.Modulith.Ordering.Repository.Entities.EventTracker>(false);
        var unitOfWork = new FakeUnitOfWork();
        var order = new Order
        {
            Id = 7305,
            CustomerId = 2305,
            CustomerFailed = true,
            CatalogConfirmed = true,
            CustomerCompensationRequested = true,
            Status = OrderStatuses.Compensating
        };
        var orderRepo = new TrackingEfRepository<Order>(order);
        var subscriber = new CustomerBalanceRefundedEventSubscriber(
            tracker,
            unitOfWork,
            orderRepo,
            NullLogger<CustomerBalanceRefundedEventSubscriber>.Instance);

        await subscriber.HandleAsync(new CustomerBalanceRefundedEvent
        {
            Id = 8305,
            OrderId = order.Id,
            CustomerId = order.CustomerId,
            Amount = 88m
        });

        Assert.False(order.CustomerCompensated);
        Assert.Equal(OrderStatuses.Compensating, order.Status);
        Assert.Equal(0, orderRepo.FetchCount);
        Assert.Equal(0, orderRepo.UpdateCount);
        Assert.Equal(1, unitOfWork.BeginCount);
        Assert.Equal(1, unitOfWork.RollbackAsyncCount);
        Assert.Equal(0, unitOfWork.CommitAsyncCount);
    }

    [Fact]
    public async Task CustomerBalanceRefunded_subscriber_marks_customer_compensation_complete_and_updates_final_status()
    {
        var tracker = new FixedMessageTracker<Adnc.Modulith.Ordering.Repository.Entities.EventTracker>(true);
        var unitOfWork = new FakeUnitOfWork();
        var order = new Order
        {
            Id = 7306,
            CustomerId = 2306,
            CustomerFailed = true,
            CatalogConfirmed = true,
            CustomerCompensationRequested = true,
            Status = OrderStatuses.Compensating
        };
        var orderRepo = new TrackingEfRepository<Order>(order);
        var subscriber = new CustomerBalanceRefundedEventSubscriber(
            tracker,
            unitOfWork,
            orderRepo,
            NullLogger<CustomerBalanceRefundedEventSubscriber>.Instance);

        await subscriber.HandleAsync(new CustomerBalanceRefundedEvent
        {
            Id = 8306,
            OrderId = order.Id,
            CustomerId = order.CustomerId,
            Amount = 88m
        });

        Assert.True(order.CustomerCompensated);
        Assert.Equal(OrderStatuses.Compensated, order.Status);
        Assert.Equal(1, orderRepo.FetchCount);
        Assert.Equal(1, orderRepo.UpdateCount);
        Assert.Equal(1, unitOfWork.BeginCount);
        Assert.Equal(0, unitOfWork.RollbackAsyncCount);
        Assert.Equal(1, unitOfWork.CommitAsyncCount);
    }

    [Fact]
    public async Task ProductStockRestored_subscriber_ignores_duplicate_message_before_touching_order_state()
    {
        var tracker = new FixedMessageTracker<Adnc.Modulith.Ordering.Repository.Entities.EventTracker>(false);
        var unitOfWork = new FakeUnitOfWork();
        var order = new Order
        {
            Id = 7307,
            ProductId = 3307,
            CatalogFailed = true,
            CustomerConfirmed = true,
            CatalogCompensationRequested = true,
            Status = OrderStatuses.Compensating
        };
        var orderRepo = new TrackingEfRepository<Order>(order);
        var subscriber = new ProductStockRestoredEventSubscriber(
            tracker,
            unitOfWork,
            orderRepo,
            NullLogger<ProductStockRestoredEventSubscriber>.Instance);

        await subscriber.HandleAsync(new ProductStockRestoredEvent
        {
            Id = 8307,
            OrderId = order.Id,
            ProductId = order.ProductId,
            Quantity = 2
        });

        Assert.False(order.CatalogCompensated);
        Assert.Equal(OrderStatuses.Compensating, order.Status);
        Assert.Equal(0, orderRepo.FetchCount);
        Assert.Equal(0, orderRepo.UpdateCount);
        Assert.Equal(1, unitOfWork.BeginCount);
        Assert.Equal(1, unitOfWork.RollbackAsyncCount);
        Assert.Equal(0, unitOfWork.CommitAsyncCount);
    }

    [Fact]
    public async Task ProductStockRestored_subscriber_marks_catalog_compensation_complete_and_updates_final_status()
    {
        var tracker = new FixedMessageTracker<Adnc.Modulith.Ordering.Repository.Entities.EventTracker>(true);
        var unitOfWork = new FakeUnitOfWork();
        var order = new Order
        {
            Id = 7308,
            ProductId = 3308,
            CatalogFailed = true,
            CustomerConfirmed = true,
            CatalogCompensationRequested = true,
            Status = OrderStatuses.Compensating
        };
        var orderRepo = new TrackingEfRepository<Order>(order);
        var subscriber = new ProductStockRestoredEventSubscriber(
            tracker,
            unitOfWork,
            orderRepo,
            NullLogger<ProductStockRestoredEventSubscriber>.Instance);

        await subscriber.HandleAsync(new ProductStockRestoredEvent
        {
            Id = 8308,
            OrderId = order.Id,
            ProductId = order.ProductId,
            Quantity = 2
        });

        Assert.True(order.CatalogCompensated);
        Assert.Equal(OrderStatuses.Compensated, order.Status);
        Assert.Equal(1, orderRepo.FetchCount);
        Assert.Equal(1, orderRepo.UpdateCount);
        Assert.Equal(1, unitOfWork.BeginCount);
        Assert.Equal(0, unitOfWork.RollbackAsyncCount);
        Assert.Equal(1, unitOfWork.CommitAsyncCount);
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
        public bool HasActiveTransaction { get; private set; }

        public int BeginCount { get; private set; }
        public int RollbackAsyncCount { get; private set; }
        public int CommitAsyncCount { get; private set; }

        public void BeginTransaction(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, bool distributed = false)
        {
            BeginCount++;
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

    private sealed class RecordingEventPublisher : IEventPublisher
    {
        public List<object> PublishedEvents { get; } = [];

        public Task PublishAsync<T>(T contentObj, string? callbackName = null, CancellationToken cancellationToken = default) where T : class, IEvent
        {
            PublishedEvents.Add(contentObj);
            return Task.CompletedTask;
        }

        public Task PublishAsync<T>(T contentObj, IDictionary<string, string?> headers, CancellationToken cancellationToken = default) where T : class, IEvent
        {
            PublishedEvents.Add(contentObj);
            return Task.CompletedTask;
        }

        public void Publish<T>(T contentObj, string? callbackName = null) where T : class, IEvent
            => PublishedEvents.Add(contentObj);

        public void Publish<T>(T contentObj, IDictionary<string, string?> headers) where T : class, IEvent
            => PublishedEvents.Add(contentObj);

        public Task PublishDelayAsync<T>(TimeSpan delayTime, T? contentObj, IDictionary<string, string?> headers, CancellationToken cancellationToken = default) where T : class, IEvent
        {
            if (contentObj is not null)
                PublishedEvents.Add(contentObj);
            return Task.CompletedTask;
        }

        public Task PublishDelayAsync<T>(TimeSpan delayTime, T? contentObj, string? callbackName = null, CancellationToken cancellationToken = default) where T : class, IEvent
        {
            if (contentObj is not null)
                PublishedEvents.Add(contentObj);
            return Task.CompletedTask;
        }

        public void PublishDelay<T>(TimeSpan delayTime, T? contentObj, IDictionary<string, string?> headers) where T : class, IEvent
        {
            if (contentObj is not null)
                PublishedEvents.Add(contentObj);
        }

        public void PublishDelay<T>(TimeSpan delayTime, T? contentObj, string? callbackName = null) where T : class, IEvent
        {
            if (contentObj is not null)
                PublishedEvents.Add(contentObj);
        }

        public Task PublishAsync<T>(string name, T? contentObj, string? callbackName = null, CancellationToken cancellationToken = default) where T : class, IEvent
        {
            if (contentObj is not null)
                PublishedEvents.Add(contentObj);
            return Task.CompletedTask;
        }

        public Task PublishAsync<T>(string name, T? contentObj, IDictionary<string, string?> headers, CancellationToken cancellationToken = default) where T : class, IEvent
        {
            if (contentObj is not null)
                PublishedEvents.Add(contentObj);
            return Task.CompletedTask;
        }

        public void Publish<T>(string name, T? contentObj, string? callbackName = null) where T : class, IEvent
        {
            if (contentObj is not null)
                PublishedEvents.Add(contentObj);
        }

        public void Publish<T>(string name, T? contentObj, IDictionary<string, string?> headers) where T : class, IEvent
        {
            if (contentObj is not null)
                PublishedEvents.Add(contentObj);
        }

        public Task PublishDelayAsync<T>(TimeSpan delayTime, string name, T? contentObj, IDictionary<string, string?> headers, CancellationToken cancellationToken = default) where T : class, IEvent
        {
            if (contentObj is not null)
                PublishedEvents.Add(contentObj);
            return Task.CompletedTask;
        }

        public Task PublishDelayAsync<T>(TimeSpan delayTime, string name, T? contentObj, string? callbackName = null, CancellationToken cancellationToken = default) where T : class, IEvent
        {
            if (contentObj is not null)
                PublishedEvents.Add(contentObj);
            return Task.CompletedTask;
        }

        public void PublishDelay<T>(TimeSpan delayTime, string name, T? contentObj, IDictionary<string, string?> headers) where T : class, IEvent
        {
            if (contentObj is not null)
                PublishedEvents.Add(contentObj);
        }

        public void PublishDelay<T>(TimeSpan delayTime, string name, T? contentObj, string? callbackName = null) where T : class, IEvent
        {
            if (contentObj is not null)
                PublishedEvents.Add(contentObj);
        }
    }

    private sealed class TrackingEfRepository<TEntity> : IEfRepository<TEntity>
        where TEntity : class
    {
        private readonly TEntity _entity;
        private readonly Queue<int> _sqlResults;

        public TrackingEfRepository(TEntity entity, params int[] sqlResults)
        {
            _entity = entity;
            _sqlResults = new Queue<int>(sqlResults);
        }

        public int FetchCount { get; private set; }
        public int UpdateCount { get; private set; }
        public int InsertCount { get; private set; }
        public int SqlCommandCount { get; private set; }
        public List<TEntity> InsertedEntities { get; } = [];

        public IAdoQuerierRepository AdoQuerier => throw new NotSupportedException();
        public IDbTransaction? CurrentDbTransaction => null;

        public Task<int> ExecuteSqlInterpolatedAsync(FormattableString sql, CancellationToken cancellationToken = default)
        {
            SqlCommandCount++;
            if (_sqlResults.Count == 0)
            {
                throw new NotSupportedException();
            }

            return Task.FromResult(_sqlResults.Dequeue());
        }
        public Task<int> ExecuteSqlRawAsync(string sql, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public IQueryable<TEntity> GetQueryable(bool writeDb = false, bool noTracking = true) => new[] { _entity }.AsQueryable();
        public IQueryable<TrdEntity> GetQueryable<TrdEntity>(bool writeDb = false, bool noTracking = true) where TrdEntity : class => throw new NotSupportedException();

        public Task<TEntity?> FetchAsync(Expression<Func<TEntity, bool>> whereExpression, Expression<Func<TEntity, dynamic>>? navigationPropertyPath = null, Expression<Func<TEntity, object>>? orderByExpression = null, bool ascending = false, bool writeDb = false, bool noTracking = true, CancellationToken cancellationToken = default)
        {
            FetchCount++;
            return Task.FromResult<TEntity?>(_entity);
        }

        public Task<TResult?> FetchAsync<TResult>(Expression<Func<TEntity, TResult>> selector, Expression<Func<TEntity, bool>> whereExpression, Expression<Func<TEntity, object>>? orderByExpression = null, bool ascending = false, bool writeDb = false, bool noTracking = true, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<int> ExecuteUpdateAsync(Expression<Func<TEntity, bool>> whereExpression, Action<UpdateSettersBuilder<TEntity>> setPropertyCalls, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<int> DeleteAsync(long keyValue, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int> DeleteAsync(TEntity entity, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int> DeleteRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int> ExecuteDeleteAsync(Expression<Func<TEntity, bool>> whereExpression, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int> InsertAsync(TEntity entity, CancellationToken cancellationToken = default)
        {
            InsertCount++;
            InsertedEntities.Add(entity);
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
    }

}
