namespace Adnc.Modulith.Ordering.Application.Subscribers;

internal static class OrderCompensationHelper
{
    public static void SetTimeoutIfMissing(Order order, DateTime now)
        => order.CompensationTimeoutAt ??= now.AddMinutes(30);

    public static async Task UpdateFinalStatusAsync(Order order, IEfRepository<Order> orderRepo)
    {
        OrderStatusTransitions.ApplyCompensationCompletion(order);
        await orderRepo.UpdateAsync(order);
    }
}
