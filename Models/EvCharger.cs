using System.Text.Json.Serialization;

namespace SmartParking_management.Models;

public class EvCharger
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("charger_code")]
    public string ChargerCode { get; set; } = string.Empty;

    [JsonPropertyName("slot_code")]
    public string SlotCode { get; set; } = string.Empty;

    [JsonPropertyName("power_kw")]
    public int PowerKw { get; set; } = 22;

    [JsonPropertyName("status")]
    public string Status { get; set; } = "ONLINE"; // ONLINE, CHARGING, MAINTENANCE

    [JsonPropertyName("current_plate")]
    public string? CurrentPlate { get; set; }

    [JsonPropertyName("notes")]
    public string Notes { get; set; } = "Hoạt động ổn định";

    [JsonPropertyName("last_checked")]
    public DateTimeOffset LastChecked { get; set; } = DateTimeOffset.UtcNow;
}
