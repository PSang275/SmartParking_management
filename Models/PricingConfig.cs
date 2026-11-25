using System.Text.Json.Serialization;

namespace SmartParking_management.Models;

public class PricingConfig
{
    [JsonPropertyName("ev_kwh_rate")]
    public int EvKwhRate { get; set; } = 4500;

    [JsonPropertyName("charger_idle_fee_per_min")]
    public int ChargerIdleFeePerMin { get; set; } = 1000;

    [JsonPropertyName("charger_idle_grace_minutes")]
    public int ChargerIdleGraceMinutes { get; set; } = 10;

    [JsonPropertyName("overtime_multiplier")]
    public double OvertimeMultiplier { get; set; } = 1.5;

    [JsonPropertyName("overtime_grace_minutes")]
    public int OvertimeGraceMinutes { get; set; } = 15;

    [JsonPropertyName("motorbike_block_rate")]
    public int MotorbikeBlockRate { get; set; } = 5000;

    [JsonPropertyName("pccc_basement_ev_lock")]
    public bool PcccBasementEvLock { get; set; } = true;

    [JsonPropertyName("last_pccc_check_time")]
    public DateTimeOffset? LastPcccCheckTime { get; set; }

    [JsonPropertyName("last_pccc_inspector")]
    public string LastPcccInspector { get; set; } = string.Empty;
}
