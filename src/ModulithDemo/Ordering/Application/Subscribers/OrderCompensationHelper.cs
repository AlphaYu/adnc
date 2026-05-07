namespace Adnc.Modulith.Ordering.Application.Subscribers;

internal static class OrderCompensationHelper
{
    public static async Task UpdateFinalStatusAsync(Order order, IEfRepository<Order> orderRepo)
    {
        OrderStatusTransitions.ApplyCompensationCompletion(order);
        await orderRepo.UpdateAsync(order);
    }
}
