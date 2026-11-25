using System.Text.Json.Serialization;

namespace SmartParking_management.Models;

public class IncidentReport
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("slot_code")]
    public string SlotCode { get; set; } = string.Empty;

    [JsonPropertyName("zone_code")]
    public string ZoneCode { get; set; } = "ZONE-EV";

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("severity")]
    public string Severity { get; set; } = "MEDIUM"; // LOW, MEDIUM, HIGH

    [JsonPropertyName("status")]
    public string Status { get; set; } = "OPEN"; // OPEN, RESOLVED

    [JsonPropertyName("assigned_to")]
    public string AssignedTo { get; set; } = "Trần Kỹ Thuật";

    [JsonPropertyName("assigned_username")]
    public string AssignedUsername { get; set; } = "technician";

    [JsonPropertyName("assigned_role")]
    public string AssignedRole { get; set; } = "TECHNICIAN";

    [JsonPropertyName("created_at")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    [JsonPropertyName("resolved_at")]
    public DateTimeOffset? ResolvedAt { get; set; }

    [JsonPropertyName("resolved_by")]
    public string? ResolvedBy { get; set; }

    [JsonPropertyName("resolution_note")]
    public string? ResolutionNote { get; set; }

    [JsonPropertyName("proof_image")]
    public string? ProofImage { get; set; }
}
