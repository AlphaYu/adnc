using Adnc.Modulith.Ordering.Application;
using Adnc.Modulith.Ordering.Repository.Entities;

namespace Adnc.Modulith.AcceptanceTests.TestCases;

public sealed class OrderStatusTransitionsTests
{
    [Fact]
    public void MarkSubmitted_sets_submitted_status()
    {
        var order = CreateOrder();

        OrderStatusTransitions.MarkSubmitted(order);

        Assert.Equal(OrderStatuses.Submitted, order.Status);
    }

    [Fact]
    public void ApplyCustomerConfirmed_sets_customer_confirmed_when_catalog_is_pending()
    {
        var order = CreateOrder();

        OrderStatusTransitions.ApplyCustomerConfirmed(order);

        Assert.Equal(OrderStatuses.CustomerConfirmed, order.Status);
    }

    [Fact]
    public void ApplyCustomerConfirmed_sets_completed_when_catalog_is_already_confirmed()
    {
        var order = CreateOrder();
        order.CatalogConfirmed = true;

        OrderStatusTransitions.ApplyCustomerConfirmed(order);

        Assert.Equal(OrderStatuses.Completed, order.Status);
    }

    [Fact]
    public void ApplyCustomerConfirmed_sets_compensating_when_catalog_has_failed()
    {
        var order = CreateOrder();
        order.CatalogFailed = true;

        OrderStatusTransitions.ApplyCustomerConfirmed(order);

        Assert.Equal(OrderStatuses.Compensating, order.Status);
    }

    [Fact]
    public void ApplyCustomerFailed_sets_failed_when_catalog_is_not_confirmed()
    {
        var order = CreateOrder();

        OrderStatusTransitions.ApplyCustomerFailed(order);

        Assert.Equal(OrderStatuses.Failed, order.Status);
    }

    [Fact]
    public void ApplyCustomerFailed_sets_compensating_when_catalog_is_already_confirmed()
    {
        var order = CreateOrder();
        order.CatalogConfirmed = true;

        OrderStatusTransitions.ApplyCustomerFailed(order);

        Assert.Equal(OrderStatuses.Compensating, order.Status);
    }

    [Fact]
    public void ApplyCatalogConfirmed_sets_catalog_confirmed_when_customer_is_pending()
    {
        var order = CreateOrder();

        OrderStatusTransitions.ApplyCatalogConfirmed(order);

        Assert.Equal(OrderStatuses.CatalogConfirmed, order.Status);
    }

    [Fact]
    public void ApplyCatalogConfirmed_sets_completed_when_customer_is_already_confirmed()
    {
        var order = CreateOrder();
        order.CustomerConfirmed = true;

        OrderStatusTransitions.ApplyCatalogConfirmed(order);

        Assert.Equal(OrderStatuses.Completed, order.Status);
    }

    [Fact]
    public void ApplyCatalogConfirmed_sets_compensating_when_customer_has_failed()
    {
        var order = CreateOrder();
        order.CustomerFailed = true;

        OrderStatusTransitions.ApplyCatalogConfirmed(order);

        Assert.Equal(OrderStatuses.Compensating, order.Status);
    }

    [Fact]
    public void ApplyCatalogFailed_sets_failed_when_customer_is_not_confirmed()
    {
        var order = CreateOrder();

        OrderStatusTransitions.ApplyCatalogFailed(order);

        Assert.Equal(OrderStatuses.Failed, order.Status);
    }

    [Fact]
    public void ApplyCatalogFailed_sets_compensating_when_customer_is_already_confirmed()
    {
        var order = CreateOrder();
        order.CustomerConfirmed = true;

        OrderStatusTransitions.ApplyCatalogFailed(order);

        Assert.Equal(OrderStatuses.Compensating, order.Status);
    }

    [Fact]
    public void ApplyCompensationCompletion_sets_compensated_when_requested_compensations_are_done()
    {
        var order = CreateOrder();
        order.CustomerFailed = true;
        order.CustomerCompensationRequested = true;
        order.CustomerCompensated = true;
        order.CatalogCompensationRequested = false;
        order.CatalogCompensated = false;

        OrderStatusTransitions.ApplyCompensationCompletion(order);

        Assert.Equal(OrderStatuses.Compensated, order.Status);
    }

    [Fact]
    public void ApplyCompensationCompletion_sets_failed_when_failure_has_no_requested_compensations()
    {
        var order = CreateOrder();
        order.CustomerFailed = true;
        order.CustomerCompensationRequested = false;
        order.CustomerCompensated = false;
        order.CatalogCompensationRequested = false;
        order.CatalogCompensated = false;

        OrderStatusTransitions.ApplyCompensationCompletion(order);

        Assert.Equal(OrderStatuses.Failed, order.Status);
    }

    [Fact]
    public void ApplyCompensationCompletion_leaves_status_unchanged_when_compensation_is_incomplete()
    {
        var order = CreateOrder();
        order.Status = OrderStatuses.Compensating;
        order.CustomerFailed = true;
        order.CustomerCompensationRequested = true;
        order.CustomerCompensated = false;

        OrderStatusTransitions.ApplyCompensationCompletion(order);

        Assert.Equal(OrderStatuses.Compensating, order.Status);
    }

    [Fact]
    public void ApplyCustomerConfirmed_then_catalog_failed_sets_compensating()
    {
        var order = CreateOrder();

        order.CustomerConfirmed = true;
        OrderStatusTransitions.ApplyCustomerConfirmed(order);
        order.CatalogFailed = true;
        OrderStatusTransitions.ApplyCatalogFailed(order);

        Assert.Equal(OrderStatuses.Compensating, order.Status);
    }

    [Fact]
    public void ApplyCatalogConfirmed_then_customer_failed_sets_compensating()
    {
        var order = CreateOrder();

        order.CatalogConfirmed = true;
        OrderStatusTransitions.ApplyCatalogConfirmed(order);
        order.CustomerFailed = true;
        OrderStatusTransitions.ApplyCustomerFailed(order);

        Assert.Equal(OrderStatuses.Compensating, order.Status);
    }

    [Fact]
    public void Applying_compensation_completion_twice_keeps_compensated_status()
    {
        var order = CreateOrder();
        order.CustomerFailed = true;
        order.CustomerCompensationRequested = true;
        order.CustomerCompensated = true;

        OrderStatusTransitions.ApplyCompensationCompletion(order);
        OrderStatusTransitions.ApplyCompensationCompletion(order);

        Assert.Equal(OrderStatuses.Compensated, order.Status);
    }

    private static Order CreateOrder()
        => new()
        {
            Status = OrderStatuses.Submitted
        };
}
