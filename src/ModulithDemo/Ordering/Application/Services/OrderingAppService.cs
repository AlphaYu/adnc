namespace Adnc.Modulith.Ordering.Application.Services;

internal class OrderingAppService(IEfRepository<Order> orderRepo, IEventPublisher eventPublisher, ICustomerOrderingFacade customerOrderingFacade, ICatalogOrderingFacade catalogOrderingFacade) : AbstractAppService, IOrderingAppService
{
    public async Task<ServiceResult<IdDto>> CreateAsync(OrderCreationDto input)
    {
        var customer = await customerOrderingFacade.GetOrderingCustomerSnapshotAsync(input.CustomerId);
        if (customer is null)
        {
            return Problem(HttpStatusCode.NotFound, "The customer does not exist.");
        }

        var product = await catalogOrderingFacade.GetOrderingProductSnapshotAsync(input.ProductId);
        if (product is null)
        {
            return Problem(HttpStatusCode.NotFound, "The product does not exist.");
        }

        var totalAmount = product.UnitPrice * input.Quantity;
        if (customer.Balance < totalAmount)
        {
            return Problem(HttpStatusCode.Conflict, "The customer balance is insufficient.");
        }

        var order = new Order
        {
            Id = IdGenerater.GetNextId(),
            CustomerId = input.CustomerId,
            ProductId = input.ProductId,
            Quantity = input.Quantity,
            UnitPrice = product.UnitPrice,
            TotalAmount = totalAmount,
            Status = OrderStatuses.Submitted,
            CompensationTimeoutAt = null,
            Items =
            [
                new OrderItem
                {
                    Id = IdGenerater.GetNextId(),
                    ProductId = input.ProductId,
                    Quantity = input.Quantity
                }
            ]
        };

        await orderRepo.InsertAsync(order);

        var @event = new OrderSubmittedEvent
        {
            Id = IdGenerater.GetNextId(),
            EventSource = nameof(CreateAsync),
            OrderId = order.Id,
            CustomerId = order.CustomerId,
            ProductId = order.ProductId,
            Quantity = order.Quantity,
            UnitPrice = order.UnitPrice,
            TotalAmount = order.TotalAmount
        };
        await eventPublisher.PublishAsync(@event);
        OrderSagaTraceHelper.Append(order, @event.Id, nameof(OrderSubmittedEvent), "Published");
        await orderRepo.UpdateAsync(order);

        return new IdDto(order.Id);
    }

    public async Task<OrderDto?> GetAsync(long id)
    {
        var order = await orderRepo.FetchAsync(x => x.Id == id);
        if (order is null)
        {
            return null;
        }

        var dto = Mapper.Map<OrderDto>(order);
        dto.SagaTrace = OrderSagaTraceHelper.Read(order.SagaTraceJson);
        dto.CompensationTimedOut = order.Status == OrderStatuses.Compensating
            && order.CompensationTimeoutAt.HasValue
            && DateTime.UtcNow >= order.CompensationTimeoutAt.Value;
        return dto;
    }

    public async Task<ServiceResult<IdDto>> RetryCompensationsAsync(long id)
    {
        var order = await orderRepo.FetchAsync(x => x.Id == id, noTracking: false);
        if (order is null)
        {
            return Problem(HttpStatusCode.NotFound, "The order does not exist.");
        }

        if (order.Status != OrderStatuses.Compensating)
        {
            return Problem(HttpStatusCode.Conflict, "The order has no compensation in progress.");
        }

        var retried = false;
        var now = DateTime.UtcNow;

        if (order.CustomerCompensationRequested && !order.CustomerCompensated)
        {
            var refundEvent = new CustomerBalanceRefundRequestedEvent
            {
                Id = IdGenerater.GetNextId(),
                EventSource = nameof(RetryCompensationsAsync),
                OrderId = order.Id,
                CustomerId = order.CustomerId,
                Amount = order.TotalAmount
            };
            await eventPublisher.PublishAsync(refundEvent);
            order.CustomerCompensationRetryCount++;
            order.CustomerCompensationLastAttemptAt = now;
            OrderSagaTraceHelper.Append(order, refundEvent.Id, nameof(CustomerBalanceRefundRequestedEvent), "RetryPublished");
            retried = true;
        }

        if (order.CatalogCompensationRequested && !order.CatalogCompensated)
        {
            var restoreEvent = new ProductStockRestoreRequestedEvent
            {
                Id = IdGenerater.GetNextId(),
                EventSource = nameof(RetryCompensationsAsync),
                OrderId = order.Id,
                ProductId = order.ProductId,
                Quantity = order.Quantity
            };
            await eventPublisher.PublishAsync(restoreEvent);
            order.CatalogCompensationRetryCount++;
            order.CatalogCompensationLastAttemptAt = now;
            OrderSagaTraceHelper.Append(order, restoreEvent.Id, nameof(ProductStockRestoreRequestedEvent), "RetryPublished");
            retried = true;
        }

        if (!retried)
        {
            return Problem(HttpStatusCode.Conflict, "The order compensation is already complete.");
        }

        await orderRepo.UpdateAsync(order);
        return new IdDto(order.Id);
    }
}
