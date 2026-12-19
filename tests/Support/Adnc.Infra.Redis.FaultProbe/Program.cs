using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

if (OperatingSystem.IsWindows())
{
    NativeMethods.SetErrorMode(0x0002);
}

var database = DispatchProxy.Create<IDatabase, FailingDatabase>();
var proxy = (FailingDatabase)database;
proxy.AlwaysFail = args.Contains("unavailable");
proxy.Slow = args.Contains("slow");
var logger = args.Contains("logger") ? new RecordingLogger() : null;
(bool Success, string LockValue) owner;
if (logger is null)
{
    owner = args.Contains("async")
        ? await DatabaseExtension.LockAsync(database, "fault-probe", 1, true)
        : DatabaseExtension.Lock(database, "fault-probe", 1, true);
}
else
{
    var methodName = args.Contains("async") ? "LockAsync" : "Lock";
    var method = typeof(DatabaseExtension).GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Static, null,
        [typeof(IDatabase), typeof(string), typeof(int), typeof(bool), typeof(ILogger)], null)!;
    var result = method.Invoke(null, [database, "fault-probe", 1, true, logger]);
    owner = args.Contains("async")
        ? await (Task<(bool Success, string LockValue)>)result!
        : ((bool Success, string LockValue))result!;
}
if (!owner.Success)
{
    throw new InvalidOperationException("The simulated lock was not acquired.");
}

var stopwatch = Stopwatch.StartNew();
var expectedAttempts = proxy.Slow ? 1 : proxy.AlwaysFail ? 2 : 3;
while (proxy.Attempts < expectedAttempts && stopwatch.Elapsed < TimeSpan.FromSeconds(8))
{
    await Task.Delay(50);
}
if (proxy.Attempts < expectedAttempts)
{
    throw new InvalidOperationException($"Expected at least {expectedAttempts} renewal attempts, got {proxy.Attempts}.");
}

await Task.Delay(1200);
var completedAttempts = proxy.Attempts;
await Task.Delay(1200);
if (proxy.Attempts != completedAttempts || (!proxy.AlwaysFail && completedAttempts != expectedAttempts))
{
    throw new InvalidOperationException("Renewal did not stop after ownership or the lease was lost.");
}
if (logger is not null && logger.Warnings < 2)
{
    throw new InvalidOperationException($"Expected renewal failure and ownership-loss warnings, got {logger.Warnings}.");
}
Console.WriteLine(proxy.Slow ? "Overlapping renewal was avoided." : proxy.AlwaysFail ? "Stopped after the lease expired." : "Recovered after one failure and stopped after ownership was lost.");

public class FailingDatabase : DispatchProxy
{
    private int _attempts;

    public int Attempts => Volatile.Read(ref _attempts);
    public bool AlwaysFail { get; set; }
    public bool Slow { get; set; }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        return targetMethod?.Name switch
        {
            "StringSet" => true,
            "StringSetAsync" => Task.FromResult(true),
            "ScriptEvaluateAsync" => Renew(),
            _ => throw new NotSupportedException(targetMethod?.Name)
        };
    }

    private Task<RedisResult> Renew()
    {
        var attempt = Interlocked.Increment(ref _attempts);
        if (Slow)
        {
            return SlowRenewal();
        }
        return AlwaysFail || attempt == 1
            ? Task.FromException<RedisResult>(new RedisConnectionException(ConnectionFailureType.UnableToConnect, "Simulated connection failure"))
            : Task.FromResult(RedisResult.Create((RedisValue)(attempt == 2 ? 1 : 0)));
    }

    private static async Task<RedisResult> SlowRenewal()
    {
        await Task.Delay(750);
        return RedisResult.Create((RedisValue)0);
    }
}

public sealed class RecordingLogger : ILogger
{
    private int _warnings;
    public int Warnings => Volatile.Read(ref _warnings);
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel logLevel) => true;
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if (logLevel == LogLevel.Warning)
        {
            Interlocked.Increment(ref _warnings);
        }
    }
}

internal static class NativeMethods
{
    [DllImport("kernel32.dll")]
    internal static extern uint SetErrorMode(uint mode);
}
