namespace Adnc.Modulith.Ordering.Application.Subscribers;

internal static class OrderCompensationHelper
{
    public static async Task UpdateFinalStatusAsync(Order order, IEfRepository<Order> orderRepo)
    {
        if (order.CustomerCompensationRequested == order.CustomerCompensated
            && order.CatalogCompensationRequested == order.CatalogCompensated
            && (order.CustomerFailed || order.CatalogFailed))
        {
            order.Status = order.CustomerCompensationRequested || order.CatalogCompensationRequested
                ? "Compensated"
                : "Failed";
        }

        await orderRepo.UpdateAsync(order);
    }
}
