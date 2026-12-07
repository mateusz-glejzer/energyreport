using System.Text.Json;

namespace EnergyReport.Messaging;

public static class EventPayload
{
    public static T Deserialize<T>(JsonElement payload) =>
        payload.Deserialize<T>(MessagingJson.Options)
            ?? throw new JsonException($"Empty payload for {typeof(T).Name}");
}
