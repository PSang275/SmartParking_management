using System.Text.Json.Serialization;

namespace SmartParking_management.Models;

public class StaffShiftAssignment
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("staff_username")]
    public string StaffUsername { get; set; } = string.Empty;

    [JsonPropertyName("staff_name")]
    public string StaffName { get; set; } = string.Empty;

    [JsonPropertyName("staff_role")]
    public string StaffRole { get; set; } = "GATE_STAFF";

    [JsonPropertyName("shift_type")]
    public string ShiftType { get; set; } = "MORNING"; // MORNING (06:00-14:00), AFTERNOON (14:00-22:00), NIGHT (22:00-06:00)

    [JsonPropertyName("shift_label")]
    public string ShiftLabel { get; set; } = "Ca Sáng (06:00 - 14:00)";

    [JsonPropertyName("assigned_area")]
    public string AssignedArea { get; set; } = "GATE"; // GATE, ZONE-EV, ZONE-NT-TH, ZONE-VIP, ALL

    [JsonPropertyName("area_label")]
    public string AreaLabel { get; set; } = "Trạm Cổng Vào/Ra";

    [JsonPropertyName("status")]
    public string Status { get; set; } = "ON_DUTY"; // ON_DUTY, STANDBY, OFF

    [JsonPropertyName("notes")]
    public string Notes { get; set; } = string.Empty;

    [JsonPropertyName("updated_at")]
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
