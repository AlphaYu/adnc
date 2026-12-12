using Adnc.Infra.Core.Guard;
using Adnc.Infra.Core.DependencyInjection;
using System.Linq.Expressions;

namespace Adnc.Infra.Core.Tests;

public sealed class CoreBehaviorTests
{
    [Fact]
    public void DateTime_timestamp_extensions_use_the_unix_epoch()
    {
        var value = new DateTime(2020, 1, 2, 3, 4, 5, 123, DateTimeKind.Utc).AddTicks(4567);
        var expected = new DateTimeOffset(value).Ticks - DateTimeOffset.UnixEpoch.Ticks;

        Assert.Equal(expected / TimeSpan.TicksPerMicrosecond, value.GetTotalMicroseconds());
        Assert.Equal(expected * 100, value.GetTotalNanoseconds());
        Assert.Equal(TimeSpan.FromTicks(expected).TotalMinutes, value.GetTotalMinutes(), precision: 10);
        Assert.Equal(TimeSpan.FromTicks(expected).TotalHours, value.GetTotalHours(), precision: 10);
        Assert.Equal(TimeSpan.FromTicks(expected).TotalDays, value.GetTotalDays(), precision: 10);
    }

    [Fact]
    public void Two_parameter_expression_combiners_bind_the_second_parameter()
    {
        Expression<Func<Left, Right, bool>> leftOrRight = (left, right) => left.Enabled || right.Enabled;
        Expression<Func<Left, Right, bool>> leftAndRight = (left, right) => left.Enabled && right.Enabled;

        var or = leftOrRight.Or((left, right) => left.Enabled && right.Enabled).Compile();
        var and = leftAndRight.And((left, right) => left.Enabled || right.Enabled).Compile();

        Assert.True(or(new Left(), new Right { Enabled = true }));
        Assert.False(and(new Left(), new Right { Enabled = true }));
        Assert.True(and(new Left { Enabled = true }, new Right { Enabled = true }));
    }

    [Fact]
    public void Generic_property_setter_sets_a_writable_property()
    {
        var model = new SetterModel();
        var property = typeof(SetterModel).GetProperty(nameof(SetterModel.Name))!;

        property.GetValueSetter<SetterModel>()(model, "updated");

        Assert.Equal("updated", model.Name);
    }

    [Fact]
    public void Invalid_date_checker_rejects_dates_outside_supported_range()
    {
        Checker.Argument.ThrowIfInvalidDate(new DateTime(2000, 1, 1), "date");

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Checker.Argument.ThrowIfInvalidDate(DateTime.MinValue, "date"));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Checker.Argument.ThrowIfInvalidDate(DateTime.MaxValue, "date"));
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(3, true)]
    [InlineData(9, false)]
    public void IsPrime_handles_non_prime_values(int value, bool expected)
    {
        Assert.Equal(expected, value.IsPrime());
    }

    [Fact]
    public async Task ForEachAsync_awaits_asynchronous_callbacks()
    {
        var values = new[] { 1, 2, 3 };
        var total = 0;

        await values.ForEachAsync(async value =>
        {
            await Task.Delay(1);
            Interlocked.Add(ref total, value);
        });

        Assert.Equal(6, total);
    }

    [Fact]
    public void Week_time_uses_monday_to_sunday_and_workweek_boundaries()
    {
        DateTime.UnixEpoch.GetWeekTime(2023, 1, out var weekStart, out var weekEnd);
        DateTime.UnixEpoch.GetWeekWorkTime(2023, 1, out var workStart, out var workEnd);

        Assert.Equal(new DateTime(2022, 12, 26), weekStart);
        Assert.Equal(new DateTime(2023, 1, 1), weekEnd);
        Assert.Equal(weekStart, workStart);
        Assert.Equal(new DateTime(2022, 12, 30), workEnd);
    }

    [Fact]
    public void StrictNext_returns_a_value_in_the_requested_range()
    {
        for (var i = 0; i < 20; i++)
        {
            var value = new Random().StrictNext(10);
            Assert.InRange(value, 0, 9);
        }

        Assert.Throws<ArgumentOutOfRangeException>(() => new Random().StrictNext(0));
    }

    [Fact]
    public void ServiceLocator_sets_the_provider_only_once()
    {
        var provider = new TestServiceProvider();

        ServiceLocator.SetProvider(provider);

        Assert.True(ServiceLocator.HasProvider());
        Assert.Same(provider, ServiceLocator.GetProvider());
        Assert.Throws<InvalidOperationException>(() => ServiceLocator.SetProvider(new TestServiceProvider()));
    }

    private sealed class Left
    {
        public bool Enabled { get; init; }
    }

    private sealed class Right
    {
        public bool Enabled { get; init; }
    }

    private sealed class SetterModel
    {
        public string Name { get; set; } = string.Empty;
    }

    private sealed class TestServiceProvider : IServiceProvider
    {
        public object? GetService(Type serviceType) => null;
    }
}
