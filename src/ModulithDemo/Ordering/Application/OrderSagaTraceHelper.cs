namespace Adnc.Modulith.Ordering.Application;

internal static class OrderSagaTraceHelper
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static void Append(Order order, long eventId, string eventName, string status, string? reason = null)
    {
        var trace = Read(order.SagaTraceJson);
        trace.Add(new SagaTraceEntryDto
        {
            EventId = eventId,
            EventName = eventName,
            Status = status,
            Reason = reason,
            OccurredAt = DateTime.UtcNow
        });

        if (trace.Count > 50)
        {
            trace.RemoveRange(0, trace.Count - 50);
        }

        order.SagaTraceJson = JsonSerializer.Serialize(trace, JsonOptions);
        order.LastEventId = eventId;
        order.LastEventName = eventName;
    }

    public static List<SagaTraceEntryDto> Read(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<SagaTraceEntryDto>>(json, JsonOptions) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
