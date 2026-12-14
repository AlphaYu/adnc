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
        OrderEventMetadata.RecordLastEvent(order, @event.Id, nameof(OrderSubmittedEvent));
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
        return dto;
    }
}
