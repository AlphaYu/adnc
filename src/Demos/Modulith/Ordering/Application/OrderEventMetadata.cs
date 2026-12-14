namespace Adnc.Modulith.Ordering.Application;

internal static class OrderEventMetadata
{
    public static void RecordLastEvent(Order order, long eventId, string eventName)
    {
        order.LastEventId = eventId;
        order.LastEventName = eventName;
    }
}
