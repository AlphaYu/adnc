using Adnc.Modulith.Ordering.Application;
using Adnc.Modulith.Ordering.Application.Contracts.Dtos;
using Adnc.Modulith.Ordering.Repository.Entities;

namespace Adnc.Modulith.AcceptanceTests.TestCases;

public sealed class OrderSagaTraceTests
{
    [Fact]
    public void Append_adds_new_trace_entry_and_updates_last_event()
    {
        var order = new Order { SagaTraceJson = "[]" };

        OrderSagaTraceHelper.Append(order, 1001, "CustomerBalanceDebitedEvent", "Confirmed");

        var trace = OrderSagaTraceHelper.Read(order.SagaTraceJson);
        Assert.Single(trace);
        Assert.Equal(1001, trace[0].EventId);
        Assert.Equal("CustomerBalanceDebitedEvent", trace[0].EventName);
        Assert.Equal("Confirmed", trace[0].Status);
        Assert.Equal(1001, order.LastEventId);
        Assert.Equal("CustomerBalanceDebitedEvent", order.LastEventName);
    }

    [Fact]
    public void Read_keeps_only_last_50_entries()
    {
        var order = new Order { SagaTraceJson = "[]" };

        for (var i = 1; i <= 55; i++)
        {
            OrderSagaTraceHelper.Append(order, i, $"Event{i}", "Processed");
        }

        var trace = OrderSagaTraceHelper.Read(order.SagaTraceJson);
        Assert.Equal(50, trace.Count);
        Assert.Equal(6, trace[0].EventId);
        Assert.Equal(55, trace[^1].EventId);
    }

    [Fact]
    public void Read_returns_empty_for_invalid_json()
    {
        var trace = OrderSagaTraceHelper.Read("{not-json");

        Assert.Empty(trace);
    }
}
