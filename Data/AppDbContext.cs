using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using SmartParking_management.Models;
using SmartParking_management.Models.ViewModels;

namespace SmartParking_management.Data;

public class AppDbContext
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;
    private readonly IConfiguration _config;
    private readonly DbInitializer _initializer;

    public string DefaultConnection => _config.GetConnectionString("DefaultConnection") ?? "";
    public string SqliteConnection => _config.GetConnectionString("SqliteConnection") ?? "Data Source=SmartParking.db";
    public string SupabaseUrl => _config["Supabase:Url"] ?? "https://jgvegymigpbgqmoylljf.supabase.co";
    public string SupabaseProjectId => _config["Supabase:ProjectId"] ?? "jgvegymigpbgqmoylljf";
    public string AnonKey => _config["Supabase:AnonKey"] ?? "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6ImpndmVneW1pZ3BiZ3Ftb3lsbGpmIiwicm9sZSI6ImFub24iLCJpYXQiOjE3OTM3ODA3NDcsImV4cCI6MjEwOTM1Njc0N30.mvoavuNlw6V4ONaYht546D1-_tgehSDwh_GvQ7tubQ8";

    public AppDbContext(HttpClient httpClient, IConfiguration config, DbInitializer initializer)
    {
        _httpClient = httpClient;
        _config = config;
        _initializer = initializer;

        _httpClient.BaseAddress = new Uri($"{SupabaseUrl.TrimEnd('/')}/rest/v1/");
        _httpClient.Timeout = TimeSpan.FromSeconds(10);
        if (!string.IsNullOrEmpty(AnonKey))
        {
            _httpClient.DefaultRequestHeaders.Remove("apikey");
            _httpClient.DefaultRequestHeaders.Add("apikey", AnonKey);
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", AnonKey);
        }
    }

    public string ServerBootId => _initializer.ServerBootId;

    public async Task<List<ParkingZone>> GetZonesAsync() { await EnsureCloudFreshAsync(); return _initializer.GetDefaultZones(); }
    public async Task<List<ParkingSlot>> GetSlotsAsync() { await EnsureCloudFreshAsync(); var s = _initializer.GetDefaultSlots(); await FlushPendingAutoExpireAsync(); return s; }
    public async Task<List<Vehicle>> GetVehiclesAsync() { await EnsureCloudFreshAsync(); return _initializer.GetDefaultVehicles(); }
    public async Task<List<Booking>> GetBookingsAsync() { await EnsureCloudFreshAsync(); var b = _initializer.GetDefaultBookings(); await FlushPendingAutoExpireAsync(); return b; }
    public async Task<List<ParkingSession>> GetSessionsAsync() { await EnsureCloudFreshAsync(); return _initializer.GetDefaultSessions(); }
    public async Task<List<User>> GetUsersAsync() { await EnsureCloudFreshAsync(); return _initializer.GetDefaultUsers(); }
    public async Task<List<MonthlyPass>> GetMonthlyPassesAsync() { await EnsureCloudFreshAsync(); return _initializer.GetDefaultMonthlyPasses(); }
    public async Task<List<EvCharger>> GetChargersAsync() { await EnsureCloudFreshAsync(); return _initializer.GetDefaultChargers(); }
    public async Task<List<IncidentReport>> GetIncidentsAsync() { await EnsureCloudFreshAsync(); return _initializer.GetDefaultIncidents(); }
    public async Task<List<AuditLog>> GetAuditLogsAsync() { await EnsureCloudFreshAsync(); return _initializer.GetDefaultAuditLogs(); }
    public async Task<List<ShiftHandover>> GetShiftHandoversAsync() { await EnsureCloudFreshAsync(); return _initializer.GetDefaultShiftHandovers(); }
    public async Task<List<StaffShiftAssignment>> GetShiftAssignmentsAsync() { await EnsureCloudFreshAsync(); return _initializer.GetDefaultShiftAssignments(); }
    public async Task<List<Voucher>> GetVouchersAsync() { await EnsureCloudFreshAsync(); return _initializer.GetDefaultVouchers(); }
    public async Task<List<PcccInspectionReport>> GetPcccReportsAsync() { await EnsureCloudFreshAsync(); return _initializer.GetDefaultPcccReports(); }
    public async Task<List<MaintenanceProof>> GetMaintenanceProofsAsync() { await EnsureCloudFreshAsync(); return _initializer.GetDefaultMaintenanceProofs(); }
    public async Task<PricingConfig> GetPricingConfigAsync() { await EnsureCloudFreshAsync(); return _initializer.GetPricingConfig(); }

    // US05 & US06: Đăng ký & Quản lý phương tiện cá nhân
    public Task<(bool Ok, string Message, Vehicle? Vehicle)> AddVehicleAsync(
        string ownerName, string? ownerPhone, string licensePlate, string vehicleType, string? brand, string? color, bool isDefault)
        => ExecuteAndSyncAsync(() => _initializer.AddVehicle(ownerName, ownerPhone, licensePlate, vehicleType, brand, color, isDefault), r => r.Ok);

    public Task<(bool Ok, string Message, Vehicle? Vehicle)> UpdateVehicleAsync(
        long id, string? licensePlate, string? vehicleType, string? brand, string? color, bool? isDefault)
        => ExecuteAndSyncAsync(() => _initializer.UpdateVehicle(id, licensePlate, vehicleType, brand, color, isDefault), r => r.Ok);

    public Task<(bool Ok, string Message)> DeleteVehicleAsync(long id)
        => ExecuteAndSyncAsync(() => _initializer.DeleteVehicle(id), r => r.Ok);

    // US07, US08 & US18: Đặt chỗ, Vé QR, Hủy & Gia hạn
    public Task<(bool Ok, string Message, Booking? Booking)> CreateBookingAsync(
        string slotCode, string licensePlate, string vehicleType, string customerName, string? customerPhone, DateTimeOffset startTime, DateTimeOffset endTime)
        => ExecuteAndSyncAsync(() => _initializer.CreateBooking(slotCode, licensePlate, vehicleType, customerName, customerPhone, startTime, endTime), r => r.Ok);

    public Task<(bool Ok, string Message, Booking? Booking)> CancelBookingAsync(long id)
        => ExecuteAndSyncAsync(() => _initializer.CancelBooking(id), r => r.Ok);

    public Task<(bool Ok, string Message, Booking? Booking)> ExtendBookingAsync(long id, int addHours)
        => ExecuteAndSyncAsync(() => _initializer.ExtendBooking(id, addHours), r => r.Ok);

    public Task<(bool Ok, string Message, Booking? Booking)> ReassignBookingSlotAsync(long id, string? targetSlotCode = null, string? actorName = null)
        => ExecuteAndSyncAsync(() => _initializer.ReassignBookingSlot(id, targetSlotCode, actorName), r => r.Ok);

    // US09, US10, US11, US12: Trạm kiểm soát cổng (/Gate)
    public Task<(bool Ok, string Message, Booking? Booking, ParkingSession? Session)> CheckInBookingAsync(string query, string? issuedCardUid = null, string? actorName = null)
        => ExecuteAndSyncAsync(() => _initializer.CheckInBooking(query, issuedCardUid, actorName), r => r.Ok);

    public Task<(bool Ok, string ActionType, string TargetTab, string Message, string? TokenOrCard, string? SlotCode, ParkingSession? Session)> TapRfidCardAsync(string rawCardOrQuery)
        => ExecuteAndSyncAsync(() => _initializer.TapRfidCard(rawCardOrQuery), r => r.Ok && r.Session is not null);

    public Task<(bool Ok, string Message, ParkingSession? Session)> WalkInCheckInAsync(
        string licensePlate, string vehicleType, string? preferredSlotCode, string? customerName, string? actorName = null)
        => ExecuteAndSyncAsync(() => _initializer.WalkInCheckIn(licensePlate, vehicleType, preferredSlotCode, customerName, actorName), r => r.Ok);

    public async Task<(bool Ok, string Message, FeeBreakdown? Breakdown)> CalculateCheckoutFeeAsync(
        string queryCodeOrPlate, double? customDurationHours, double? customOvertimeHours, double? evKwh, int? idleMinutes)
    {
        await EnsureCloudFreshAsync();
        return _initializer.CalculateCheckoutFee(queryCodeOrPlate, customDurationHours, customOvertimeHours, evKwh, idleMinutes);
    }

    public Task<(bool Ok, string Message, ParkingSession? Session)> ConfirmCheckoutPaymentAsync(
        string queryCodeOrPlate, string paymentMethod, double? customDurationHours, double? customOvertimeHours, double? evKwh, int? idleMinutes, string? actorName = null)
        => ExecuteAndSyncAsync(() => _initializer.ConfirmCheckoutPayment(queryCodeOrPlate, paymentMethod, customDurationHours, customOvertimeHours, evKwh, idleMinutes, actorName), r => r.Ok);

    // US28 & US37: Gói vé tháng & Voucher cộng dồn
    public Task<(bool Ok, string Message, MonthlyPass? Pass)> RegisterMonthlyPassAsync(
        string customerName, string customerPhone, string licensePlate, string vehicleType, string slotCode, int months, string? voucherCode = null)
        => ExecuteAndSyncAsync(() => _initializer.RegisterMonthlyPass(customerName, customerPhone, licensePlate, vehicleType, slotCode, months, voucherCode), r => r.Ok);

    public Task<(bool Ok, string Message, MonthlyPass? Pass)> RenewMonthlyPassAsync(long passId, int addMonths, string? voucherCode = null)
        => ExecuteAndSyncAsync(() => _initializer.RenewMonthlyPass(passId, addMonths, voucherCode), r => r.Ok);

    // US14 & US36: Kỹ thuật EV & Checklist PCCC B1 có ảnh nghiệm thu
    public Task<(bool Ok, string Message, EvCharger? Charger)> UpdateEvChargerAsync(long id, string status, string? notes, string? actorName = null, string? proofImage = null)
        => ExecuteAndSyncAsync(() => _initializer.UpdateEvCharger(id, status, notes, actorName, proofImage), r => r.Ok);

    public Task<(bool Ok, string Message, ParkingSlot? Slot)> ToggleSlotMaintenanceAsync(string slotCode, bool lockForMaintenance, string? actorName = null, string? proofImage = null, string? resolutionNote = null)
        => ExecuteAndSyncAsync(() => _initializer.ToggleSlotMaintenance(slotCode, lockForMaintenance, actorName, proofImage, resolutionNote), r => r.Ok);

    public Task<(bool Ok, string Message, PricingConfig Config, PcccInspectionReport? Report)> ConfirmPcccInspectionAsync(
        string? inspectorName, string? shiftWindow = null, List<string>? checklistItems = null, string? notes = null, string? proofImage = null)
        => ExecuteAndSyncAsync(() => _initializer.ConfirmPcccInspection(inspectorName, shiftWindow, checklistItems, notes, proofImage), r => r.Ok);

    public Task<(bool Ok, string Message, PcccInspectionReport? Report)> ApprovePcccReportAsync(long id, string? managerName, string? reviewNote)
        => ExecuteAndSyncAsync(() => _initializer.ApprovePcccReport(id, managerName, reviewNote), r => r.Ok);

    public Task<(bool Ok, string Message, MaintenanceProof? Proof)> ApproveMaintenanceProofAsync(long id, string? managerName)
        => ExecuteAndSyncAsync(() => _initializer.ApproveMaintenanceProof(id, managerName), r => r.Ok);

    // US15: Quản lý ca & Điều phối sự cố
    public Task<(bool Ok, string Message, IncidentReport? Incident)> CreateIncidentAsync(
        string slotCode, string zoneCode, string title, string severity, string assignedTo, string? assignedUsername = null, string? actorName = null)
        => ExecuteAndSyncAsync(() => _initializer.CreateIncident(slotCode, zoneCode, title, severity, assignedTo, assignedUsername, actorName), r => r.Ok);

    public Task<(bool Ok, string Message, IncidentReport? Incident)> ResolveIncidentAsync(
        long id, string? resolutionNote = null, string? proofImage = null, string? resolvedBy = null, bool requireProof = false)
        => ExecuteAndSyncAsync(() => _initializer.ResolveIncident(id, resolutionNote, proofImage, resolvedBy, requireProof), r => r.Ok);

    // US22, US23 & US27: Cấu hình Giá/Phân khu & Xuất Excel Kế toán
    public Task<(bool Ok, string Message, PricingConfig Config)> UpdatePricingConfigAsync(
        int? evKwhRate, int? chargerIdleFeePerMin, double? overtimeMultiplier, int? motorbikeBlockRate)
        => ExecuteAndSyncAsync(() => _initializer.UpdatePricingConfig(evKwhRate, chargerIdleFeePerMin, overtimeMultiplier, motorbikeBlockRate), r => r.Ok);

    public Task<(bool Ok, string Message, ParkingZone? Zone)> UpdateZoneInfoAsync(
        long id, int? hourlyRate, int? overnightRate, int? capacity, string? description, bool? isActive)
        => ExecuteAndSyncAsync(() => _initializer.UpdateZoneInfo(id, hourlyRate, overnightRate, capacity, description, isActive), r => r.Ok);

    public async Task<string> BuildAccountantExcelReportAsync(DateTime? fromDate, DateTime? toDate)
    {
        await EnsureCloudFreshAsync();
        return _initializer.BuildAccountantExcelReport(fromDate, toDate);
    }

    public string BuildAccountantExcelReport(DateTime? fromDate, DateTime? toDate)
        => _initializer.BuildAccountantExcelReport(fromDate, toDate);

    // US35: Bàn giao ca 3 trạng thái & Phân ca làm việc
    public Task<(bool Ok, string Message, ShiftHandover? Handover)> SubmitShiftHandoverAsync(
        string? submittedBy, string? submittedRole, string? notes,
        string? submittedUsername = null, string? shiftWindow = null,
        int? actualCashTotal = null, string? varianceReason = null,
        int? pettyCashHandover = null,
        bool? barrierOk = null, string? barrierNote = null,
        bool? qrScannerOk = null, string? qrScannerNote = null,
        bool? walkiePrinterOk = null, string? walkiePrinterNote = null)
        => ExecuteAndSyncAsync(() => _initializer.SubmitShiftHandover(
            submittedBy, submittedRole, notes, submittedUsername, shiftWindow,
            actualCashTotal, varianceReason, pettyCashHandover,
            barrierOk, barrierNote, qrScannerOk, qrScannerNote, walkiePrinterOk, walkiePrinterNote), r => r.Ok);

    public Task<(bool Ok, string Message, ShiftHandover? Handover)> AcknowledgeShiftHandoverAsync(long id, string? acknowledgedBy, string? acknowledgedUsername = null)
        => ExecuteAndSyncAsync(() => _initializer.AcknowledgeShiftHandover(id, acknowledgedBy, acknowledgedUsername), r => r.Ok);

    public Task<(bool Ok, string Message, ShiftHandover? Handover)> DisputeShiftHandoverAsync(long id, string? disputedBy, string? disputeReason, string? disputedUsername = null)
        => ExecuteAndSyncAsync(() => _initializer.DisputeShiftHandover(id, disputedBy, disputeReason, disputedUsername), r => r.Ok);

    public Task<(bool Ok, string Message, ShiftHandover? Handover)> ResolveDisputedHandoverAsync(long id, string? managerName, string? resolutionNote)
        => ExecuteAndSyncAsync(() => _initializer.ResolveDisputedHandover(id, managerName, resolutionNote), r => r.Ok);

    public Task<(bool Ok, string Message, ShiftHandover? Handover)> StartShiftWithoutHandoverAsync(
        string? staffUsername, string? staffName, int actualPettyCash,
        bool barrierOk, bool qrScannerOk, bool walkiePrinterOk,
        string? issueNotes, bool reportIncidentToManager)
        => ExecuteAndSyncAsync(() => _initializer.StartShiftWithoutHandover(
            staffUsername, staffName, actualPettyCash,
            barrierOk, qrScannerOk, walkiePrinterOk,
            issueNotes, reportIncidentToManager), r => r.Ok);

    public Task<(bool Ok, string Message, StaffShiftAssignment? Assignment)> UpsertShiftAssignmentAsync(
        long? id, string staffUsername, string shiftType, string assignedArea, string status, string? notes, string? actorName = null)
        => ExecuteAndSyncAsync(() => _initializer.UpsertShiftAssignment(id, staffUsername, shiftType, assignedArea, status, notes, actorName), r => r.Ok);

    public Task<(bool Ok, string Message)> DeleteShiftAssignmentAsync(long id)
        => ExecuteAndSyncAsync(() => _initializer.DeleteShiftAssignment(id), r => r.Ok);

    public async Task<(bool Ok, string DetectedPlate, string StatusType, string TargetTab, string Message, string? TokenOrCode, string? SlotCode)> LookupPlateAlprAsync(string raw)
    {
        await EnsureCloudFreshAsync();
        return _initializer.LookupPlateAlpr(raw);
    }

    // US37 & US38: Voucher & Giải phóng No-show > 30 phút
    public Task<(bool Ok, string Message, Voucher? Voucher)> CreateVoucherAsync(string code, string title, int discountPercent, string applicableTarget, int validDays)
        => ExecuteAndSyncAsync(() => _initializer.CreateVoucher(code, title, discountPercent, applicableTarget, validDays), r => r.Ok);

    public Task<(bool Ok, string Message, Voucher? Voucher)> ToggleVoucherAsync(long id)
        => ExecuteAndSyncAsync(() => _initializer.ToggleVoucher(id), r => r.Ok);

    public async Task<(bool Ok, string Message, Voucher? Voucher)> ValidateVoucherAsync(string code, string? zoneCode)
    {
        await EnsureCloudFreshAsync();
        return _initializer.ValidateVoucher(code, zoneCode);
    }

    public Task<(bool Ok, string Message, int ReleasedCount)> ReleaseNoShowBookingsAsync(string? actorName)
        => ExecuteAndSyncAsync(() => _initializer.ReleaseNoShowBookings(actorName), r => r.Ok && r.ReleasedCount > 0);

    // US32: Tài khoản & Vai trò
    public Task<(bool Ok, string Message, User? User)> CreateUserAsync(
        string username, string fullName, string? phone, string? email, string role, string? password)
        => ExecuteAndSyncAsync(() => _initializer.CreateUser(username, fullName, phone, email, role, password), r => r.Ok);

    public Task<(bool Ok, string Message, User? User)> UpdateUserRoleAndStatusAsync(
        long id, string? fullName, string? phone, string? role, string? status)
        => ExecuteAndSyncAsync(() => _initializer.UpdateUserRoleAndStatus(id, fullName, phone, role, status), r => r.Ok);

    public Task<(bool Ok, string Message)> DeleteUserAsync(long id)
        => ExecuteAndSyncAsync(() => _initializer.DeleteUser(id), r => r.Ok);

    public async Task<SmartParkingViewModel> BuildViewModelAsync(string activeTab, string pageTitle, string pageSubtitle, string currentRole = "ADMIN")
    {
        await EnsureCloudFreshAsync();
        var slots = _initializer.GetDefaultSlots();
        var bookings = _initializer.GetDefaultBookings();
        await FlushPendingAutoExpireAsync();

        return new SmartParkingViewModel
        {
            ActiveTab = activeTab,
            CurrentRole = currentRole,
            PageTitle = pageTitle,
            PageSubtitle = pageSubtitle,
            SupabaseProjectId = SupabaseProjectId,
            SupabaseUrl = SupabaseUrl,
            Zones = _initializer.GetDefaultZones(),
            Slots = slots,
            Vehicles = _initializer.GetDefaultVehicles(),
            Bookings = bookings,
            Sessions = _initializer.GetDefaultSessions(),
            Users = _initializer.GetDefaultUsers(),
            MonthlyPasses = _initializer.GetDefaultMonthlyPasses(),
            Chargers = _initializer.GetDefaultChargers(),
            Incidents = _initializer.GetDefaultIncidents(),
            AuditLogs = _initializer.GetDefaultAuditLogs(),
            ShiftHandovers = _initializer.GetDefaultShiftHandovers(),
            ShiftAssignments = _initializer.GetDefaultShiftAssignments(),
            Vouchers = _initializer.GetDefaultVouchers(),
            PcccReports = _initializer.GetDefaultPcccReports(),
            MaintenanceProofs = _initializer.GetDefaultMaintenanceProofs(),
            Pricing = _initializer.GetPricingConfig()
        };
    }

    // =========================================================================
    // SUPABASE CLOUD SYNC ENGINE (Đọc khi khởi động & Đồng bộ 2 chiều)
    // =========================================================================
    private async Task EnsureCloudFreshAsync(bool forceCheck = false)
    {
        if (!forceCheck && _initializer.CloudInitialized &&
            (DateTimeOffset.UtcNow - _initializer.LastCloudCheckUtc).TotalMilliseconds < 1500)
        {
            return;
        }

        await _initializer.CloudGate.WaitAsync();
        try
        {
            if (!forceCheck && _initializer.CloudInitialized &&
                (DateTimeOffset.UtcNow - _initializer.LastCloudCheckUtc).TotalMilliseconds < 1500)
            {
                return;
            }

            await PullLatestFromSupabaseCoreAsync();
        }
        finally
        {
            _initializer.CloudGate.Release();
        }
    }

    private async Task<T> ExecuteAndSyncAsync<T>(Func<T> mutate, Func<T, bool> shouldPersist)
    {
        await _initializer.CloudGate.WaitAsync();
        try
        {
            await PullLatestFromSupabaseCoreAsync();
            var result = mutate();
            bool expiredTriggered = _initializer.ConsumeAutoExpireSyncFlag();
            if (shouldPersist(result) || expiredTriggered)
            {
                await PushLatestToSupabaseCoreAsync();
            }
            return result;
        }
        finally
        {
            _initializer.CloudGate.Release();
        }
    }

    private async Task FlushPendingAutoExpireAsync()
    {
        if (!_initializer.ConsumeAutoExpireSyncFlag()) return;
        await _initializer.CloudGate.WaitAsync();
        try
        {
            await PushLatestToSupabaseCoreAsync();
        }
        finally
        {
            _initializer.CloudGate.Release();
        }
    }

    private async Task PullLatestFromSupabaseCoreAsync()
    {
        try
        {
            var metaResp = await _httpClient.GetAsync("smartpark_cloud_state?id=eq.main&select=version");
            if (!metaResp.IsSuccessStatusCode)
            {
                _initializer.CloudInitialized = true;
                _initializer.LastCloudCheckUtc = DateTimeOffset.UtcNow;
                return;
            }

            var metaJson = await metaResp.Content.ReadAsStringAsync();
            var metas = JsonSerializer.Deserialize<List<CloudVersionRow>>(metaJson, JsonOpts);
            if (metas is null || metas.Count == 0)
            {
                // Lần đầu tiên chạy: đẩy dữ liệu gốc sạch lên Supabase Cloud
                if (!_initializer.CloudInitialized)
                {
                    await PushLatestToSupabaseCoreAsync();
                }
                _initializer.CloudInitialized = true;
                _initializer.LastCloudCheckUtc = DateTimeOffset.UtcNow;
                return;
            }

            var remoteVersion = metas[0].Version;
            if (!_initializer.CloudInitialized || remoteVersion > _initializer.CloudVersion)
            {
                var fullResp = await _httpClient.GetAsync("smartpark_cloud_state?id=eq.main&select=version,state_json");
                if (fullResp.IsSuccessStatusCode)
                {
                    var fullJson = await fullResp.Content.ReadAsStringAsync();
                    var rows = JsonSerializer.Deserialize<List<CloudStateRow>>(fullJson, JsonOpts);
                    var cloudSnap = rows?.FirstOrDefault()?.StateJson;
                    if (rows is { Count: > 0 } && cloudSnap is not null)
                    {
                        _initializer.ImportSnapshot(cloudSnap, rows[0].Version);
                    }
                }
            }

            _initializer.CloudInitialized = true;
            _initializer.LastCloudCheckUtc = DateTimeOffset.UtcNow;
        }
        catch
        {
            _initializer.CloudInitialized = true;
            _initializer.LastCloudCheckUtc = DateTimeOffset.UtcNow;
        }
    }

    private async Task PushLatestToSupabaseCoreAsync()
    {
        try
        {
            var nextVersion = _initializer.CloudVersion + 1;
            var snap = _initializer.ExportSnapshot(nextVersion);

            var payload = new[]
            {
                new
                {
                    id = "main",
                    version = nextVersion,
                    state_json = snap,
                    updated_at = DateTimeOffset.UtcNow
                }
            };

            var req = new HttpRequestMessage(HttpMethod.Post, "smartpark_cloud_state?on_conflict=id")
            {
                Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
            };
            req.Headers.Add("Prefer", "resolution=merge-duplicates,return=minimal");

            var resp = await _httpClient.SendAsync(req);
            if (resp.IsSuccessStatusCode)
            {
                _initializer.CloudVersion = nextVersion;
                _initializer.CloudInitialized = true;
                _initializer.LastCloudCheckUtc = DateTimeOffset.UtcNow;
                _ = MirrorTablesToSupabaseAsync(snap);
            }
        }
        catch
        {
        }
    }

    // Đồng bộ bản sao dữ liệu sang các bảng quan hệ Supabase để kiểm tra trực tiếp trên Table Editor
    private async Task MirrorTablesToSupabaseAsync(SmartParkStateSnapshot snap)
    {
        try
        {
            await UpsertSupabaseTableAsync("ev_chargers", snap.Chargers.Select(c => new
            {
                id = c.Id,
                charger_code = c.ChargerCode,
                slot_code = c.SlotCode,
                power_kw = c.PowerKw,
                status = c.Status,
                current_plate = c.CurrentPlate,
                notes = c.Notes,
                last_checked = c.LastChecked
            }));

            await UpsertSupabaseTableAsync("vouchers", snap.Vouchers.Select(v => new
            {
                id = v.Id,
                code = v.Code,
                title = v.Title,
                discount_percent = v.DiscountPercent,
                applicable_target = v.ApplicableTarget,
                is_active = v.IsActive,
                expiry_date = v.ExpiryDate,
                usage_count = v.UsageCount
            }));

            await UpsertSupabaseTableAsync("staff_shift_assignments", snap.ShiftAssignments.Select(s => new
            {
                id = s.Id,
                staff_username = s.StaffUsername,
                staff_name = s.StaffName,
                staff_role = s.StaffRole,
                shift_type = s.ShiftType,
                shift_label = s.ShiftLabel,
                assigned_area = s.AssignedArea,
                area_label = s.AreaLabel,
                status = s.Status,
                notes = s.Notes
            }));

            await UpsertSupabaseTableAsync("pricing_config", new[]
            {
                new
                {
                    id = 1L,
                    ev_kwh_rate = snap.Pricing.EvKwhRate,
                    charger_idle_fee_per_min = snap.Pricing.ChargerIdleFeePerMin,
                    charger_idle_grace_minutes = snap.Pricing.ChargerIdleGraceMinutes,
                    overtime_multiplier = snap.Pricing.OvertimeMultiplier,
                    overtime_grace_minutes = snap.Pricing.OvertimeGraceMinutes,
                    motorbike_block_rate = snap.Pricing.MotorbikeBlockRate,
                    pccc_basement_ev_lock = snap.Pricing.PcccBasementEvLock,
                    last_pccc_check_time = snap.Pricing.LastPcccCheckTime,
                    last_pccc_inspector = snap.Pricing.LastPcccInspector
                }
            });

            if (snap.MonthlyPasses.Count > 0)
            {
                await UpsertSupabaseTableAsync("monthly_passes", snap.MonthlyPasses.Select(m => new
                {
                    id = m.Id,
                    pass_code = m.PassCode,
                    customer_name = m.CustomerName,
                    customer_phone = m.CustomerPhone,
                    license_plate = m.LicensePlate,
                    vehicle_type = m.VehicleType,
                    slot_code = m.SlotCode,
                    zone_code = m.ZoneCode,
                    months = m.Months,
                    monthly_rate = m.MonthlyBasePrice,
                    discount_percent = m.DiscountPercent,
                    voucher_code = (string?)null,
                    voucher_discount_percent = 0,
                    total_amount = m.TotalAmount,
                    start_date = m.StartDate,
                    end_date = m.EndDate,
                    status = m.Status,
                    created_at = m.CreatedAt
                }));
            }

            if (snap.Incidents.Count > 0)
            {
                await UpsertSupabaseTableAsync("incidents", snap.Incidents.Select(i => new
                {
                    id = i.Id,
                    incident_code = $"INC-{i.Id:D4}",
                    slot_code = i.SlotCode,
                    zone_code = i.ZoneCode,
                    title = i.Title,
                    severity = i.Severity,
                    assigned_to = i.AssignedTo,
                    assigned_username = i.AssignedUsername,
                    status = i.Status,
                    resolution_note = i.ResolutionNote,
                    proof_image = i.ProofImage,
                    resolved_by = i.ResolvedBy,
                    created_at = i.CreatedAt,
                    resolved_at = i.ResolvedAt
                }));
            }

            if (snap.AuditLogs.Count > 0)
            {
                await UpsertSupabaseTableAsync("audit_logs", snap.AuditLogs.Take(100).Select(a => new
                {
                    id = a.Id,
                    timestamp = a.Timestamp,
                    actor_name = a.ActorName,
                    actor_role = a.ActorRole,
                    category = a.Category,
                    action = a.Action,
                    target = a.Target,
                    details = a.Details
                }));
            }

            if (snap.ShiftHandovers.Count > 0)
            {
                await UpsertSupabaseTableAsync("shift_handovers", snap.ShiftHandovers.Select(h => new
                {
                    id = h.Id,
                    handover_code = h.ShiftCode,
                    shift_type = h.ShiftWindow,
                    shift_window = h.ShiftWindow,
                    submitted_by = h.SubmittedBy,
                    submitted_username = h.SubmittedUsername,
                    submitted_role = h.SubmittedRole,
                    acknowledged_by = h.AcknowledgedBy,
                    acknowledged_username = (string?)null,
                    status = h.Status,
                    expected_cash = h.CashTotal,
                    actual_cash = h.ActualCashTotal,
                    variance = h.CashVariance,
                    variance_reason = h.VarianceReason,
                    petty_cash = h.PettyCashHandover,
                    barrier_ok = h.BarrierOk,
                    barrier_note = h.BarrierNote,
                    qr_scanner_ok = h.QrScannerOk,
                    qr_scanner_note = h.QrScannerNote,
                    walkie_printer_ok = h.WalkiePrinterOk,
                    walkie_printer_note = h.WalkiePrinterNote,
                    notes = h.Notes,
                    dispute_reason = h.DisputeReason,
                    resolution_note = h.ManagerResolutionNote,
                    created_at = h.CreatedAt,
                    acknowledged_at = h.AcknowledgedAt
                }));
            }

            if (snap.PcccReports.Count > 0)
            {
                await UpsertSupabaseTableAsync("pccc_reports", snap.PcccReports.Select(p => new
                {
                    id = p.Id,
                    report_code = p.ReportCode,
                    inspector_name = p.InspectorName,
                    shift_window = p.ShiftWindow,
                    checklist_items = p.ChecklistItems,
                    notes = p.Notes,
                    proof_image = p.ProofImage,
                    status = p.Status,
                    reviewed_by = p.ReviewedBy,
                    review_note = p.ReviewNote,
                    created_at = p.CreatedAt,
                    reviewed_at = p.ReviewedAt
                }));
            }

            if (snap.MaintenanceProofs.Count > 0)
            {
                await UpsertSupabaseTableAsync("maintenance_proofs", snap.MaintenanceProofs.Select(m => new
                {
                    id = m.Id,
                    proof_code = $"PRF-{m.Id:D4}",
                    target_type = m.TargetType,
                    target_code = m.TargetCode,
                    submitted_by = m.TechnicianName,
                    resolution_note = m.ResolutionNote,
                    proof_image = m.ProofImage,
                    status = m.Status,
                    approved_by = m.ReviewedBy,
                    created_at = m.CreatedAt,
                    approved_at = m.ReviewedAt
                }));
            }
        }
        catch
        {
        }
    }

    private async Task UpsertSupabaseTableAsync<T>(string table, IEnumerable<T> rows)
    {
        var list = rows.ToList();
        if (list.Count == 0) return;

        var req = new HttpRequestMessage(HttpMethod.Post, $"{table}?on_conflict=id")
        {
            Content = new StringContent(JsonSerializer.Serialize(list), Encoding.UTF8, "application/json")
        };
        req.Headers.Add("Prefer", "resolution=merge-duplicates,return=minimal");
        await _httpClient.SendAsync(req);
    }

    private sealed class CloudVersionRow
    {
        [System.Text.Json.Serialization.JsonPropertyName("version")]
        public long Version { get; set; }
    }

    private sealed class CloudStateRow
    {
        [System.Text.Json.Serialization.JsonPropertyName("version")]
        public long Version { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("state_json")]
        public SmartParkStateSnapshot? StateJson { get; set; }
    }
}
