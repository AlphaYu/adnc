using System.Collections.Concurrent;
using System.Diagnostics;
using Adnc.Infra.Redis.Caching.Core.Diagnostics;

namespace Adnc.Infra.Redis.Caching.IntegrationTests;

public sealed class CacheDiagnosticsTests(CacheFixture fixture) : CacheTestBase(fixture), IClassFixture<CacheFixture>
{
    [Fact]
    public void Set_emits_matching_before_after_and_error_events()
    {
        using var capture = new DiagnosticCapture();
        var events = capture.Events;
        var good = Key("diagnostic-good");
        var bad = Key("diagnostic-bad");
        Cache.Set(good, "value", TimeSpan.FromMinutes(1));
        Assert.Throws<ArgumentNullException>(() => Cache.Set<string?>(bad, null, TimeSpan.FromMinutes(1)));

        var before = events.Where(e => e.Key == CachingDiagnosticListenerExtensions.CachingBeforeSetCache)
            .Select(e => Assert.IsType<DiagnosticDataWrapper<BeforeSetRequestEventData>>(e.Value))
            .Where(e => e.EventData.Dict.ContainsKey(good) || e.EventData.Dict.ContainsKey(bad))
            .ToArray();
        var success = Assert.Single(before, e => e.EventData.Dict.ContainsKey(good));
        var failure = Assert.Single(before, e => e.EventData.Dict.ContainsKey(bad));
        Assert.Equal("value", success.EventData.Dict[good]);
        Assert.Null(failure.EventData.Dict[bad]);
        Assert.Contains(events, e => e.Key == CachingDiagnosticListenerExtensions.CachingAfterSetCache
            && e.Value is DiagnosticDataWrapper data && data.OperationId == success.OperationId);
        Assert.Contains(events, e => e.Key == CachingDiagnosticListenerExtensions.CachingErrorSetCache
            && e.Value is DiagnosticExceptionWrapper data && data.OperationId == failure.OperationId
            && data.Exception is ArgumentNullException);
    }

    private sealed class DiagnosticCapture : IObserver<DiagnosticListener>, IObserver<KeyValuePair<string, object?>>, IDisposable
    {
        private readonly IDisposable _listeners;
        private readonly ConcurrentBag<IDisposable> _subscriptions = [];
        public ConcurrentQueue<KeyValuePair<string, object?>> Events { get; } = new();

        public DiagnosticCapture() => _listeners = DiagnosticListener.AllListeners.Subscribe(this);

        public void OnCompleted() { }
        public void OnError(Exception error) { }
        public void OnNext(DiagnosticListener listener)
        {
            if (listener.Name == CachingDiagnosticListenerExtensions.DiagnosticListenerName)
            {
                _subscriptions.Add(listener.Subscribe(this));
            }
        }

        public void OnNext(KeyValuePair<string, object?> value) => Events.Enqueue(value);

        public void Dispose()
        {
            _listeners.Dispose();
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }
        }
    }
}
