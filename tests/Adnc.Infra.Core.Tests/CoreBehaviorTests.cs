using Adnc.Infra.Core.Guard;
using Adnc.Infra.Core.DependencyInjection;
using Adnc.Infra.Core.Json;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.Caching;
using System.Text.Json;
using System.Xml;

namespace Adnc.Infra.Core.Tests;

public sealed class CoreBehaviorTests
{
    [Theory]
    [InlineData(DateTimeKind.Utc, false)]
    [InlineData(DateTimeKind.Utc, true)]
    [InlineData(DateTimeKind.Local, false)]
    [InlineData(DateTimeKind.Local, true)]
    [InlineData(DateTimeKind.Unspecified, false)]
    [InlineData(DateTimeKind.Unspecified, true)]
    public void High_precision_unix_timestamps_use_the_utc_instant(DateTimeKind kind, bool nanoseconds)
    {
        var utc = new DateTime(2020, 6, 15, 12, 0, 0, DateTimeKind.Utc).AddTicks(1234);
        var value = kind switch
        {
            DateTimeKind.Utc => utc,
            DateTimeKind.Local => utc.ToLocalTime(),
            _ => DateTime.SpecifyKind(utc.ToLocalTime(), DateTimeKind.Unspecified)
        };
        var ticksSinceEpoch = new DateTimeOffset(value).UtcTicks - DateTimeOffset.UnixEpoch.Ticks;

        if (nanoseconds)
        {
            Assert.Equal(ticksSinceEpoch * 100, value.GetTotalNanoseconds());
        }
        else
        {
            Assert.Equal(ticksSinceEpoch / TimeSpan.TicksPerMicrosecond, value.GetTotalMicroseconds());
        }
    }

    [Fact]
    public void TrimStringFields_skips_nonpublic_and_readonly_accessors()
    {
        var model = new TrimAccessorsModel();

        model.TrimStringFields();

        Assert.Equal("editable", model.Editable);
        Assert.Null(model.NullValue);
        Assert.Equal("  read only  ", model.ReadOnly);
        Assert.Equal("  private setter  ", model.PrivateSetter);
        Assert.Equal("  private getter  ", model.ReadWriteOnly());
    }

    [Fact]
    public void TrimStringFields_skips_string_indexers()
    {
        var model = new TrimIndexerModel();

        model.TrimStringFields();

        Assert.Equal("editable", model.Editable);
    }

    [Theory]
    [InlineData(59, "59min ago")]
    [InlineData(60, "1h ago")]
    [InlineData(61, "1h ago")]
    [InlineData(120, "2h ago")]
    [InlineData(-1, "-1min ago")]
    [InlineData(1440, "1/1")]
    public void DateDiff_formats_hour_boundary_without_changing_other_ranges(int minutes, string expected)
    {
        var start = new DateTime(2026, 1, 1);
        var end = start.AddMinutes(minutes);

        Assert.Equal(expected, start.DateDiff(end));
    }

    [Fact]
    public void DistinctBy_supports_repeated_and_partial_enumeration()
    {
        var result = IEnumerableExtensions.DistinctBy(new[] { 1, 1, 2 }, value => value);

        Assert.Equal(new[] { 1 }, result.Take(1));
        Assert.Equal(new[] { 1, 2 }, result);
        Assert.Equal(new[] { 1, 2 }, result);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task ForEachAsync_waits_for_started_tasks_when_enumeration_or_callback_fails(
        bool failInEnumerator, bool startedTaskFails)
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var expectedMessage = failInEnumerator ? "enumeration failed" : "callback failed";

        IEnumerable<int> Source()
        {
            yield return 1;
            if (failInEnumerator)
            {
                throw new InvalidOperationException(expectedMessage);
            }
            yield return 2;
        }

        Task Callback(int value) => value == 1
            ? gate.Task
            : throw new InvalidOperationException(expectedMessage);

        var operation = Source().ForEachAsync(Callback);
        try
        {
            Assert.False(operation.IsCompleted);

            if (startedTaskFails)
            {
                gate.SetException(new InvalidOperationException("started task failed"));
            }
            else
            {
                gate.SetResult();
            }

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => operation);
            Assert.Equal(expectedMessage, exception.Message);
        }
        finally
        {
            gate.TrySetResult();
            _ = gate.Task.Exception;
        }
    }

    [Fact]
    public async Task ForEachAsync_waits_for_started_tasks_if_callback_returns_null()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var operation = new[] { 1, 2 }.ForEachAsync(value => value == 1 ? gate.Task : null!);

        try
        {
            Assert.False(operation.IsCompleted);
            gate.SetResult();
            await Assert.ThrowsAsync<ArgumentException>(() => operation);
        }
        finally
        {
            gate.TrySetResult();
        }
    }

    [Theory]
    [InlineData(2024, 12, 30, 1)]
    [InlineData(2018, 12, 31, 1)]
    [InlineData(2021, 1, 1, 53)]
    public void Monday_week_number_uses_iso_rules(int year, int month, int day, int expected)
    {
        var date = new DateTime(year, month, day);

        Assert.Equal(expected, date.WeekOfYear(DayOfWeek.Monday));
        Assert.Equal(date.WeekOfYear(), date.WeekOfYear(DayOfWeek.Monday));
    }

    [Fact]
    public void Non_monday_week_number_retains_its_existing_calendar_rule()
    {
        var date = new DateTime(2024, 12, 30);

        Assert.Equal(53, date.WeekOfYear(DayOfWeek.Sunday));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Nanosecond_timestamp_throws_when_outside_long_range(bool beforeEpoch)
    {
        var boundaryTicks = beforeEpoch ? long.MinValue / 100 : long.MaxValue / 100;
        var boundary = DateTime.UnixEpoch.AddTicks(boundaryTicks);
        var outOfRange = DateTime.UnixEpoch.AddTicks(boundaryTicks + (beforeEpoch ? -1 : 1));

        Assert.Equal(boundaryTicks * 100, boundary.GetTotalNanoseconds());
        Assert.Throws<OverflowException>(() => outOfRange.GetTotalNanoseconds());
    }

    [Fact]
    public void Length_guard_reports_parameter_name_and_message()
    {
        Checker.Argument.ThrowIfNotEqualLength(2, 2, "value");

        var exception = Assert.Throws<ArgumentException>(() =>
            Checker.Argument.ThrowIfNotEqualLength(1, 2, "value"));

        Assert.Equal("value", exception.ParamName);
        Assert.Contains("must be equal to 2", exception.Message);
    }

    [Fact]
    public void Default_json_options_preserve_custom_date_format_for_nullable_and_non_nullable_values()
    {
        using var culture = new InvariantCultureScope();
        var options = SystemTextJson.GetAdncDefaultOptions();
        var date = new DateTime(2024, 7, 8, 13, 14, 15, 123, DateTimeKind.Utc);
        var value = new DateModel { Required = date, Optional = date };

        var json = JsonSerializer.Serialize(value, options);
        var result = JsonSerializer.Deserialize<DateModel>(json, options)!;

        Assert.Equal("""{"required":"2024-07-08 13:14:15","optional":"2024-07-08 13:14:15"}""", json);
        Assert.Equal(new DateTime(2024, 7, 8, 13, 14, 15), result.Required);
        Assert.Equal(result.Required, result.Optional);
    }

    [Fact]
    public void Default_json_options_handle_nullable_and_invalid_dates()
    {
        using var culture = new InvariantCultureScope();
        var options = SystemTextJson.GetAdncDefaultOptions();

        Assert.Equal("null", JsonSerializer.Serialize<DateTime?>(null, options));
        Assert.Null(JsonSerializer.Deserialize<DateTime?>("null", options));
        Assert.Null(JsonSerializer.Deserialize<DateTime?>("\"invalid date\"", options));
        Assert.Throws<FormatException>(() => JsonSerializer.Deserialize<DateTime>("\"invalid date\"", options));
    }

    [Fact]
    public void Default_json_options_accept_comments_and_case_insensitive_properties()
    {
        using var culture = new InvariantCultureScope();
        var result = JsonSerializer.Deserialize<DateModel>(
            """{"REQUIRED": /* date */ "2024-07-08 13:14:15"}""",
            SystemTextJson.GetAdncDefaultOptions());

        Assert.NotNull(result);
        Assert.Equal(new DateTime(2024, 7, 8, 13, 14, 15), result.Required);
    }

    [Fact]
    public void Week_boundaries_cross_years_and_reject_invalid_week_numbers()
    {
        DateTime.UnixEpoch.GetWeekTime(2020, 53, out var start, out var end);
        DateTime.UnixEpoch.GetWeekWorkTime(2020, 53, out var workStart, out var workEnd);

        Assert.Equal(new DateTime(2020, 12, 28), start);
        Assert.Equal(new DateTime(2021, 1, 3), end);
        Assert.Equal(start, workStart);
        Assert.Equal(new DateTime(2021, 1, 1), workEnd);
        Assert.Equal(53, new DateTime(2021, 1, 1).WeekOfYear());
        Assert.Throws<ArgumentOutOfRangeException>(() => DateTime.UnixEpoch.GetWeekTime(2020, 0, out _, out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => DateTime.UnixEpoch.GetWeekTime(2021, 53, out _, out _));
    }

    [Theory]
    [InlineData(2024, 12, 30, 1)]
    [InlineData(2018, 12, 31, 1)]
    [InlineData(2021, 1, 1, 53)]
    [InlineData(2021, 1, 4, 1)]
    [InlineData(2020, 12, 31, 53)]
    public void Week_number_uses_iso_week_across_year_boundaries(int year, int month, int day, int expected)
    {
        Assert.Equal(expected, new DateTime(year, month, day).WeekOfYear());
    }

    [Fact]
    public void Unix_timestamps_handle_epoch_and_dates_before_epoch()
    {
        var epoch = DateTime.UnixEpoch;
        var before = epoch.AddSeconds(-1);

        Assert.Equal(0, epoch.GetTotalSeconds());
        Assert.Equal(0, epoch.GetTotalMilliseconds());
        Assert.Equal(-1, before.GetTotalSeconds());
        Assert.Equal(-1_000, before.GetTotalMilliseconds());
        Assert.Equal(-1_000_000, before.GetTotalMicroseconds());
        Assert.Equal(-1_000_000_000, before.GetTotalNanoseconds());
    }

    [Fact]
    public void Conditional_expression_combiners_preserve_predicates_and_short_circuit()
    {
        Expression<Func<Left, bool>> enabled = value => value.Enabled;
        Expression<Func<Left, bool>> checkName = value => value.Name!.StartsWith("A");
        var disabled = new Left();
        var active = new Left { Enabled = true, Name = "Alpha" };

        Assert.True(enabled.OrIf(false, checkName).Compile()(active));
        Assert.False(enabled.AndIf(true, checkName).Compile()(disabled));
        Assert.True(enabled.OrIf(true, checkName).Compile()(new Left { Enabled = true }));
        Assert.True(enabled.OrIf(true, checkName).Compile()(active));
        Assert.True(enabled.AndIf(true, checkName).Compile()(active));
        Assert.Same(enabled, enabled.AndIf(false, checkName));
    }

    [Fact]
    public void Member_expressions_handle_boxing_and_reject_non_member_expressions()
    {
        Expression<Func<SetterModel, object>> boxed = model => model.Age;
        Expression<Func<SetterModel, int>> calculation = model => model.Age + 1;

        Assert.Equal(nameof(SetterModel.Age), boxed.GetProperty()!.Name);
        Assert.Equal(nameof(SetterModel.Age), boxed.GetMemberName());
        Assert.Throws<ArgumentException>(() => calculation.GetMemberInfo());
    }

    [Fact]
    public void Reflection_accessors_modify_boxed_struct_properties()
    {
        object boxed = new ValueModel { Age = 10 };
        var property = typeof(ValueModel).GetProperty(nameof(ValueModel.Age))!;

        property.GetValueSetter()(boxed, 42);

        Assert.Equal(42, property.GetValueGetter()(boxed));
        Assert.Equal(42, ((ValueModel)boxed).Age);
    }

    [Fact]
    public async Task ForEachAsync_propagates_callback_failures()
    {
        var values = new[] { 1, 2 };

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            values.ForEachAsync(async value =>
            {
                await Task.Yield();
                if (value == 2)
                {
                    throw new InvalidOperationException("callback failed");
                }
            }));

        Assert.Equal("callback failed", exception.Message);
    }

    [Fact]
    public void Argument_guards_accept_inclusive_date_and_integer_boundaries()
    {
        var min = new DateTime(1900, 1, 1);
        var max = new DateTime(9999, 12, 31, 23, 59, 59, 999);

        Checker.Argument.ThrowIfInvalidDate(min, "date");
        Checker.Argument.ThrowIfInvalidDate(max, "date");
        Checker.Argument.ThrowIfOutOfRange(1, 1, 3, "value");
        Checker.Argument.ThrowIfOutOfRange(3, 1, 3, "value");
        Assert.Equal("date", Assert.Throws<ArgumentOutOfRangeException>(() =>
            Checker.Argument.ThrowIfInvalidDate(min.AddTicks(-1), "date")).ParamName);
        Assert.Equal("date", Assert.Throws<ArgumentOutOfRangeException>(() =>
            Checker.Argument.ThrowIfInvalidDate(max.AddTicks(1), "date")).ParamName);
        Assert.Equal("value", Assert.Throws<ArgumentOutOfRangeException>(() =>
            Checker.Argument.ThrowIfOutOfRange(0, 1, 3, "value")).ParamName);
        Assert.Equal("value", Assert.Throws<ArgumentOutOfRangeException>(() =>
            Checker.Argument.ThrowIfOutOfRange(4, 1, 3, "value")).ParamName);
    }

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

        public string? Name { get; init; }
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

    private sealed class TrimAccessorsModel
    {
        public TrimAccessorsModel() { }

        public string Editable { get; set; } = "  editable  ";

        public string? NullValue { get; set; }

        public string ReadOnly => "  read only  ";

        public string PrivateSetter { get; private set; } = "  private setter  ";

        public string WriteOnly { private get; set; } = "  private getter  ";

        public string ReadWriteOnly() => WriteOnly;
    }

    private sealed class TrimIndexerModel
    {
        public TrimIndexerModel() { }

        public string Editable { get; set; } = "  editable  ";

        public string this[int index]
        {
            get => throw new InvalidOperationException();
            set => throw new InvalidOperationException();
        }
    }

    private sealed class DateModel
    {
        public DateTime Required { get; init; }

        public DateTime? Optional { get; init; }
    }

    private struct ValueModel
    {
        public int Age { get; set; }
    }

    private sealed class InvariantCultureScope : IDisposable
    {
        private readonly CultureInfo _previous = CultureInfo.CurrentCulture;

        public InvariantCultureScope() => CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

        public void Dispose() => CultureInfo.CurrentCulture = _previous;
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
