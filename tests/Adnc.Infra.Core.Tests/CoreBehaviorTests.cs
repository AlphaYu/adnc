using Adnc.Infra.Core.Guard;
using Adnc.Infra.Core.DependencyInjection;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.Caching;
using System.Xml;

namespace Adnc.Infra.Core.Tests;

public sealed class CoreBehaviorTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CreateInstance_reports_actual_and_requested_types(bool withArguments)
    {
        var type = typeof(List<int>);
        var expected = $"Cannot cast instance of '{type}' to '{typeof(IDisposable)}'.";

        if (withArguments)
        {
            Assert.Equal(expected, Assert.Throws<InvalidCastException>(() => type.CreateInstance<IDisposable>(1)).Message);
            Assert.IsType<List<int>>(type.CreateInstance<IEnumerable<int>>(1));
        }
        else
        {
            Assert.Equal(expected, Assert.Throws<InvalidCastException>(() => type.CreateInstance<IDisposable>()).Message);
            Assert.IsType<List<int>>(type.CreateInstance<IEnumerable<int>>());
        }
    }

    [Fact]
    public void Member_expressions_validate_null()
    {
        Expression<Func<FieldModel, string>>? missing = null;

        Assert.Equal("expression", Assert.Throws<ArgumentNullException>(() => missing!.GetMemberInfo()).ParamName);
    }

    [Fact]
    public void Field_expressions_are_not_treated_as_properties()
    {
        Expression<Func<FieldModel, string>> field = value => value.Name;
        Expression<Func<PropertyModel, string>> property = value => value.Name;

        Assert.Null(field.GetProperty());
        Assert.Equal(nameof(PropertyModel.Name), property.GetProperty()!.Name);
    }

    [Fact]
    public void AddIf_validates_predicate()
    {
        var values = new List<int>();
        Assert.Equal("predicate", Assert.Throws<ArgumentNullException>(() => values.AddIf(null!, 1)).ParamName);
        values.AddIf(value => value > 0, 1);
        Assert.Equal(new[] { 1 }, values);
    }

    [Fact]
    public void ForEach_validates_source()
    {
        Assert.Equal("source", Assert.Throws<ArgumentNullException>(() => IEnumerableExtensions.ForEach<int>(null!, _ => { })).ParamName);
    }

    [Fact]
    public void ForEach_validates_action_even_for_empty_source()
    {
        IEnumerable<int> values = Array.Empty<int>();
        Assert.Equal("action", Assert.Throws<ArgumentNullException>(() => values.ForEach(null!)).ParamName);

        var total = 0;
        ((IEnumerable<int>)new[] { 1 }).ForEach(value => total += value);
        Assert.Equal(1, total);
    }

    [Fact]
    public void Xml_documentation_only_treats_missing_files_as_unavailable()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"adnc-core-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        var name = $"AdncCoreTest{Guid.NewGuid():N}";
        var assembly = new TestAssembly(name, Path.Combine(directory, name + ".dll"));
        var xmlPath = Path.ChangeExtension(assembly.Location, ".xml");

        try
        {
            File.WriteAllText(xmlPath, "<doc>");
            Assert.Throws<XmlException>(() => assembly.XmlFromAssembly());
            Assert.Throws<XmlException>(() => assembly.XmlFromAssembly());

            File.WriteAllText(xmlPath, "<doc><members /></doc>");
            Assert.NotNull(assembly.XmlFromAssembly());
        }
        finally
        {
            MemoryCache.Default.Remove($"XmlDoc.{name}");
            MemoryCache.Default.Remove($"XmlDoc.Fail.{name}");
            File.Delete(xmlPath);
            Directory.Delete(directory);
        }
    }

    [Fact]
    public void Xml_documentation_returns_null_when_file_is_missing()
    {
        var name = $"AdncCoreMissing{Guid.NewGuid():N}";
        var assembly = new TestAssembly(name, Path.Combine(Path.GetTempPath(), name + ".dll"));

        try
        {
            Assert.Null(assembly.XmlFromAssembly());
            Assert.Null(assembly.XmlFromAssembly());
        }
        finally
        {
            MemoryCache.Default.Remove($"XmlDoc.{name}");
            MemoryCache.Default.Remove($"XmlDoc.Fail.{name}");
        }
    }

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
    public void Generic_property_getter_reads_value_type_properties()
    {
        var model = new SetterModel { Age = 42 };
        var property = typeof(SetterModel).GetProperty(nameof(SetterModel.Age))!;

        var value = property.GetValueGetter<SetterModel>()(model);

        Assert.Equal(42, value);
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

        Assert.Equal(new DateTime(2023, 1, 2), weekStart);
        Assert.Equal(new DateTime(2023, 1, 8), weekEnd);
        Assert.Equal(weekStart, workStart);
        Assert.Equal(new DateTime(2023, 1, 6), workEnd);
    }

    [Fact]
    public void Date_helpers_use_explicit_boundaries_and_calendar_values()
    {
        var year = DateTime.Today.Year;
        DateTime.Today.GetDateFormat(2, out var firstDay, out var lastDay);

        Assert.Equal($"{year}-02-01", firstDay);
        Assert.Equal($"{year}-02-{DateTime.IsLeapYear(year) switch { true => "29", false => "28" }}", lastDay);
        Assert.Equal(53, DateTime.UnixEpoch.GetWeekAmount(2020));
        Assert.Equal(52, DateTime.UnixEpoch.GetWeekAmount(2021));
        Assert.True("1800-01-02".IsDateTime());
        Assert.False("1800-01-01".IsDateTime());
        Assert.False(((string?)null).IsDateTime());
        Assert.Throws<ArgumentOutOfRangeException>(() => DateTime.Today.GetDateFormat(13, out _, out _));
    }

    [Fact]
    public void String_and_time_helpers_validate_edge_cases()
    {
        Assert.Empty(string.Empty.ToBytes());
        Assert.Throws<ArgumentOutOfRangeException>(() => "x".Repeat(-1));
        Assert.Equal("1m0s", DateTime.UnixEpoch.GetDiffTime(DateTime.UnixEpoch.AddMinutes(1)));
        Assert.Equal("-1m0s", DateTime.UnixEpoch.AddMinutes(1).GetDiffTime(DateTime.UnixEpoch));
        Assert.Equal("01:02:03", DateTime.UnixEpoch.GetTimeDelay(DateTime.UnixEpoch.AddHours(1).AddMinutes(2).AddSeconds(3)));
        Assert.Equal("-01:02:03", DateTime.UnixEpoch.AddHours(1).AddMinutes(2).AddSeconds(3).GetTimeDelay(DateTime.UnixEpoch));
        Assert.Equal("1mo0s", new DateTime(2024, 1, 31).GetDiffTime(new DateTime(2024, 2, 29)));
        Assert.Equal("1", new DateTime(2024, 1, 1).GetWeekNumberOfDay());
        Assert.Throws<ArgumentOutOfRangeException>(() => new Random().NextGauss(0, -1));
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

        public int Age { get; set; }
    }

    private class PropertyModel
    {
        public string Name { get; set; } = string.Empty;
    }

    private sealed class FieldModel : PropertyModel
    {
        public new string Name = string.Empty;
    }

    private sealed class TestAssembly(string name, string location) : Assembly
    {
        public override string Location => location;
        public override AssemblyName GetName() => new(name);
    }

    private sealed class TestServiceProvider : IServiceProvider
    {
        public object? GetService(Type serviceType) => null;
    }
}
