using Adnc.Modulith.Ordering.Application.Subscribers;
using Adnc.Modulith.Ordering.Repository.Entities;

namespace Adnc.Modulith.AcceptanceTests.TestCases;

public sealed class OrderCompensationTimeoutTests
{
    [Fact]
    public void StartTimeoutIfMissing_sets_deadline_from_first_compensation_request()
    {
        var now = new DateTime(2026, 12, 14, 16, 0, 0, DateTimeKind.Utc);
        var order = new Order();

        OrderCompensationHelper.SetTimeoutIfMissing(order, now);

        Assert.Equal(now.AddMinutes(30), order.CompensationTimeoutAt);
    }

    [Fact]
    public void StartTimeoutIfMissing_does_not_extend_existing_deadline()
    {
        var firstDeadline = new DateTime(2026, 12, 14, 16, 30, 0, DateTimeKind.Utc);
        var order = new Order { CompensationTimeoutAt = firstDeadline };

        OrderCompensationHelper.SetTimeoutIfMissing(order, firstDeadline.AddMinutes(10));

        Assert.Equal(firstDeadline, order.CompensationTimeoutAt);
    }
}
