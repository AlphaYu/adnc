namespace Adnc.Modulith.Ordering.Application;

internal static class OrderStatusTransitions
{
    public static void MarkSubmitted(Order order)
        => order.Status = OrderStatuses.Submitted;

    public static void ApplyCustomerConfirmed(Order order)
        => order.Status = order.CatalogFailed
            ? OrderStatuses.Compensating
            : order.CatalogConfirmed
                ? OrderStatuses.Completed
                : OrderStatuses.CustomerConfirmed;

    public static void ApplyCustomerFailed(Order order)
        => order.Status = order.CatalogConfirmed
            ? OrderStatuses.Compensating
            : OrderStatuses.Failed;

    public static void ApplyCatalogConfirmed(Order order)
        => order.Status = order.CustomerFailed
            ? OrderStatuses.Compensating
            : order.CustomerConfirmed
                ? OrderStatuses.Completed
                : OrderStatuses.CatalogConfirmed;

    public static void ApplyCatalogFailed(Order order)
        => order.Status = order.CustomerConfirmed
            ? OrderStatuses.Compensating
            : OrderStatuses.Failed;

    public static void ApplyCompensationCompletion(Order order)
    {
        if (order.CustomerCompensationRequested == order.CustomerCompensated
            && order.CatalogCompensationRequested == order.CatalogCompensated
            && (order.CustomerFailed || order.CatalogFailed))
        {
            order.Status = order.CustomerCompensationRequested || order.CatalogCompensationRequested
                ? OrderStatuses.Compensated
                : OrderStatuses.Failed;
        }
    }
}
