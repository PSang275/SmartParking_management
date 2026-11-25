using System.Text.Json.Serialization;

namespace SmartParking_management.Models;

public class MaintenanceProof
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("target_type")]
    public string TargetType { get; set; } = "CHARGER"; // CHARGER, SLOT, INCIDENT

    [JsonPropertyName("target_code")]
    public string TargetCode { get; set; } = string.Empty;

    [JsonPropertyName("action_label")]
    public string ActionLabel { get; set; } = string.Empty;

    [JsonPropertyName("technician_name")]
    public string TechnicianName { get; set; } = "Trần Kỹ Thuật";

    [JsonPropertyName("resolution_note")]
    public string ResolutionNote { get; set; } = string.Empty;

    [JsonPropertyName("proof_image")]
    public string ProofImage { get; set; } = string.Empty;

    [JsonPropertyName("status")]
    public string Status { get; set; } = "PENDING_REVIEW"; // PENDING_REVIEW, APPROVED

    [JsonPropertyName("reviewed_by")]
    public string? ReviewedBy { get; set; }

    [JsonPropertyName("reviewed_at")]
    public DateTimeOffset? ReviewedAt { get; set; }

    [JsonPropertyName("created_at")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
