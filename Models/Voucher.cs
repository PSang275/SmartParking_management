using System.Text.Json.Serialization;

namespace SmartParking_management.Models;

public class Voucher
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("code")]
    public string Code { get; set; } = string.Empty;

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("discount_percent")]
    public int DiscountPercent { get; set; } = 10;

    [JsonPropertyName("applicable_target")]
    public string ApplicableTarget { get; set; } = "ALL"; // ALL, EV, MONTHLY_PASS

    [JsonPropertyName("is_active")]
    public bool IsActive { get; set; } = true;

    [JsonPropertyName("expiry_date")]
    public DateTimeOffset ExpiryDate { get; set; } = DateTimeOffset.UtcNow.AddMonths(2);

    [JsonPropertyName("usage_count")]
    public int UsageCount { get; set; }
}
