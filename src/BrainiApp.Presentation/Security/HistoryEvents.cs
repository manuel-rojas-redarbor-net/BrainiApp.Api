using System.Text.Json;

namespace BrainiApp.Presentation.Security;

public static class HistoryEvents
{
    public static string Append(string? history, string action, string user)
    {
        List<object> events;
        try { events = history is null ? [] : JsonSerializer.Deserialize<List<object>>(history) ?? []; }
        catch (JsonException) { events = []; }
        events.Add(new { at = DateTime.UtcNow, user, action });
        return JsonSerializer.Serialize(events);
    }
}
