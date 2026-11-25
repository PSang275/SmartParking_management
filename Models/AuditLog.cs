using System.Text.Json.Serialization;

namespace SmartParking_management.Models;

public class AuditLog
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("timestamp")]
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;

    [JsonPropertyName("actor_name")]
    public string ActorName { get; set; } = "Hệ thống";

    [JsonPropertyName("actor_role")]
    public string ActorRole { get; set; } = "ADMIN";

    [JsonPropertyName("category")]
    public string Category { get; set; } = "SYSTEM"; // PRICING, GATE, MAINTENANCE, INCIDENT, USER, BOOKING, HANDOVER

    [JsonPropertyName("action")]
    public string Action { get; set; } = string.Empty;

    [JsonPropertyName("target")]
    public string Target { get; set; } = string.Empty;

    [JsonPropertyName("details")]
    public string Details { get; set; } = string.Empty;
}
