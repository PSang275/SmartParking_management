using System.Text.Json.Serialization;

namespace SmartParking_management.Models;

public class PcccInspectionReport
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("report_code")]
    public string ReportCode { get; set; } = string.Empty;

    [JsonPropertyName("inspector_name")]
    public string InspectorName { get; set; } = "Trần Kỹ Thuật";

    [JsonPropertyName("shift_window")]
    public string ShiftWindow { get; set; } = "Ca Sáng (06:00 - 14:00)";

    [JsonPropertyName("checklist_items")]
    public List<string> ChecklistItems { get; set; } = [];

    [JsonPropertyName("checklist_summary")]
    public string ChecklistSummary { get; set; } = "5/5 hạng mục đạt chuẩn";

    [JsonPropertyName("notes")]
    public string Notes { get; set; } = string.Empty;

    [JsonPropertyName("proof_image")]
    public string ProofImage { get; set; } = string.Empty;

    [JsonPropertyName("status")]
    public string Status { get; set; } = "PENDING_REVIEW"; // PENDING_REVIEW, APPROVED

    [JsonPropertyName("reviewed_by")]
    public string? ReviewedBy { get; set; }

    [JsonPropertyName("reviewed_at")]
    public DateTimeOffset? ReviewedAt { get; set; }

    [JsonPropertyName("review_note")]
    public string? ReviewNote { get; set; }

    [JsonPropertyName("created_at")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
