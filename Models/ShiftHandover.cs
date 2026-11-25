using System.Text.Json.Serialization;

namespace SmartParking_management.Models;

public class ShiftHandover
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("shift_code")]
    public string ShiftCode { get; set; } = string.Empty;

    [JsonPropertyName("submitted_username")]
    public string SubmittedUsername { get; set; } = string.Empty;

    [JsonPropertyName("submitted_by")]
    public string SubmittedBy { get; set; } = string.Empty;

    [JsonPropertyName("submitted_role")]
    public string SubmittedRole { get; set; } = "GATE_STAFF";

    [JsonPropertyName("shift_window")]
    public string ShiftWindow { get; set; } = "Ca Sáng (06:00 - 14:00)";

    [JsonPropertyName("cash_total")]
    public int CashTotal { get; set; }

    [JsonPropertyName("actual_cash_total")]
    public int ActualCashTotal { get; set; }

    [JsonPropertyName("cash_variance")]
    public int CashVariance { get; set; }

    [JsonPropertyName("variance_reason")]
    public string VarianceReason { get; set; } = string.Empty;

    [JsonPropertyName("petty_cash_handover")]
    public int PettyCashHandover { get; set; } = 500000;

    [JsonPropertyName("qr_transfer_total")]
    public int QrTransferTotal { get; set; }

    // 3 thiết bị thực tế của Trạm Cổng QR Ticketless: Barrier, Camera / Máy quét QR, Bộ đàm & Máy in vé QR
    [JsonPropertyName("barrier_ok")]
    public bool BarrierOk { get; set; } = true;

    [JsonPropertyName("barrier_note")]
    public string BarrierNote { get; set; } = string.Empty;

    [JsonPropertyName("qr_scanner_ok")]
    public bool QrScannerOk { get; set; } = true;

    [JsonPropertyName("qr_scanner_note")]
    public string QrScannerNote { get; set; } = string.Empty;

    [JsonPropertyName("walkie_printer_ok")]
    public bool WalkiePrinterOk { get; set; } = true;

    [JsonPropertyName("walkie_printer_note")]
    public string WalkiePrinterNote { get; set; } = string.Empty;

    [JsonPropertyName("completed_turns")]
    public int CompletedTurns { get; set; }

    [JsonPropertyName("active_vehicles_count")]
    public int ActiveVehiclesCount { get; set; }

    [JsonPropertyName("open_incidents_count")]
    public int OpenIncidentsCount { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = "PENDING_ACK"; // PENDING_ACK, ACKNOWLEDGED, DISPUTED, RESOLVED_BY_MANAGER

    [JsonPropertyName("acknowledged_by")]
    public string? AcknowledgedBy { get; set; }

    [JsonPropertyName("acknowledged_at")]
    public DateTimeOffset? AcknowledgedAt { get; set; }

    [JsonPropertyName("disputed_by")]
    public string? DisputedBy { get; set; }

    [JsonPropertyName("dispute_reason")]
    public string? DisputeReason { get; set; }

    [JsonPropertyName("disputed_at")]
    public DateTimeOffset? DisputedAt { get; set; }

    [JsonPropertyName("manager_resolution_note")]
    public string? ManagerResolutionNote { get; set; }

    [JsonPropertyName("notes")]
    public string Notes { get; set; } = string.Empty;

    [JsonPropertyName("created_at")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
