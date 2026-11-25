using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using SmartParking_management.Models;
using SmartParking_management.Models.ViewModels;

namespace SmartParking_management.Data;

public class AppDbContext
{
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
        _httpClient.Timeout = TimeSpan.FromSeconds(3);
        if (!string.IsNullOrEmpty(AnonKey))
        {
            _httpClient.DefaultRequestHeaders.Remove("apikey");
            _httpClient.DefaultRequestHeaders.Add("apikey", AnonKey);
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", AnonKey);
        }
    }

    public string ServerBootId => _initializer.ServerBootId;
    public Task<List<ParkingZone>> GetZonesAsync() => Task.FromResult(_initializer.GetDefaultZones());
    public Task<List<ParkingSlot>> GetSlotsAsync() => Task.FromResult(_initializer.GetDefaultSlots());
    public Task<List<Vehicle>> GetVehiclesAsync() => Task.FromResult(_initializer.GetDefaultVehicles());
    public Task<List<Booking>> GetBookingsAsync() => Task.FromResult(_initializer.GetDefaultBookings());
    public Task<List<ParkingSession>> GetSessionsAsync() => Task.FromResult(_initializer.GetDefaultSessions());
    public Task<List<User>> GetUsersAsync() => Task.FromResult(_initializer.GetDefaultUsers());
    public Task<List<MonthlyPass>> GetMonthlyPassesAsync() => Task.FromResult(_initializer.GetDefaultMonthlyPasses());
    public Task<List<EvCharger>> GetChargersAsync() => Task.FromResult(_initializer.GetDefaultChargers());
    public Task<List<IncidentReport>> GetIncidentsAsync() => Task.FromResult(_initializer.GetDefaultIncidents());
    public Task<List<AuditLog>> GetAuditLogsAsync() => Task.FromResult(_initializer.GetDefaultAuditLogs());
    public Task<List<ShiftHandover>> GetShiftHandoversAsync() => Task.FromResult(_initializer.GetDefaultShiftHandovers());
    public Task<List<StaffShiftAssignment>> GetShiftAssignmentsAsync() => Task.FromResult(_initializer.GetDefaultShiftAssignments());
    public Task<List<Voucher>> GetVouchersAsync() => Task.FromResult(_initializer.GetDefaultVouchers());
    public Task<List<PcccInspectionReport>> GetPcccReportsAsync() => Task.FromResult(_initializer.GetDefaultPcccReports());
    public Task<List<MaintenanceProof>> GetMaintenanceProofsAsync() => Task.FromResult(_initializer.GetDefaultMaintenanceProofs());
    public Task<PricingConfig> GetPricingConfigAsync() => Task.FromResult(_initializer.GetPricingConfig());

    // US05 & US06: Vehicles CRUD
    public Task<(bool Ok, string Message, Vehicle? Vehicle)> AddVehicleAsync(
        string ownerName, string? ownerPhone, string licensePlate, string vehicleType, string? brand, string? color, bool isDefault)
        => Task.FromResult(_initializer.AddVehicle(ownerName, ownerPhone, licensePlate, vehicleType, brand, color, isDefault));

    public Task<(bool Ok, string Message, Vehicle? Vehicle)> UpdateVehicleAsync(
        long id, string? licensePlate, string? vehicleType, string? brand, string? color, bool? isDefault)
        => Task.FromResult(_initializer.UpdateVehicle(id, licensePlate, vehicleType, brand, color, isDefault));

    public Task<(bool Ok, string Message)> DeleteVehicleAsync(long id)
        => Task.FromResult(_initializer.DeleteVehicle(id));

    // US07, US08 & US18: Bookings
    public async Task<(bool Ok, string Message, Booking? Booking)> CreateBookingAsync(
        string slotCode, string licensePlate, string vehicleType, string customerName, string? customerPhone, DateTimeOffset startTime, DateTimeOffset endTime)
    {
        var res = _initializer.CreateBooking(slotCode, licensePlate, vehicleType, customerName, customerPhone, startTime, endTime);
        if (res.Ok && res.Booking is not null)
        {
            _ = TryPostSupabaseAsync("bookings", new
            {
                booking_code = res.Booking.BookingCode,
                customer_name = res.Booking.CustomerName,
                customer_phone = res.Booking.CustomerPhone,
                license_plate = res.Booking.LicensePlate,
                vehicle_type = res.Booking.VehicleType,
                slot_id = res.Booking.SlotId,
                slot_code = res.Booking.SlotCode,
                start_time = res.Booking.StartTime,
                end_time = res.Booking.EndTime,
                status = res.Booking.Status
            });
        }
        return await Task.FromResult(res);
    }

    public Task<(bool Ok, string Message, Booking? Booking)> CancelBookingAsync(long id)
        => Task.FromResult(_initializer.CancelBooking(id));

    public Task<(bool Ok, string Message, Booking? Booking)> ExtendBookingAsync(long id, int addHours)
        => Task.FromResult(_initializer.ExtendBooking(id, addHours));

    public Task<(bool Ok, string Message, Booking? Booking)> ReassignBookingSlotAsync(long id, string? targetSlotCode = null, string? actorName = null)
        => Task.FromResult(_initializer.ReassignBookingSlot(id, targetSlotCode, actorName));

    // US09, US10, US11, US12: Gate Check-in / RFID Tap / Walk-in / Checkout Fee / Payment
    public Task<(bool Ok, string Message, Booking? Booking, ParkingSession? Session)> CheckInBookingAsync(string query, string? issuedCardUid = null, string? actorName = null)
        => Task.FromResult(_initializer.CheckInBooking(query, issuedCardUid, actorName));

    public Task<(bool Ok, string ActionType, string TargetTab, string Message, string? TokenOrCard, string? SlotCode, ParkingSession? Session)> TapRfidCardAsync(string rawCardOrQuery)
        => Task.FromResult(_initializer.TapRfidCard(rawCardOrQuery));

    public Task<(bool Ok, string Message, ParkingSession? Session)> WalkInCheckInAsync(
        string licensePlate, string vehicleType, string? preferredSlotCode, string? customerName, string? actorName = null)
        => Task.FromResult(_initializer.WalkInCheckIn(licensePlate, vehicleType, preferredSlotCode, customerName, actorName));

    public Task<(bool Ok, string Message, FeeBreakdown? Breakdown)> CalculateCheckoutFeeAsync(
        string queryCodeOrPlate, double? customDurationHours, double? customOvertimeHours, double? evKwh, int? idleMinutes)
        => Task.FromResult(_initializer.CalculateCheckoutFee(queryCodeOrPlate, customDurationHours, customOvertimeHours, evKwh, idleMinutes));

    public Task<(bool Ok, string Message, ParkingSession? Session)> ConfirmCheckoutPaymentAsync(
        string queryCodeOrPlate, string paymentMethod, double? customDurationHours, double? customOvertimeHours, double? evKwh, int? idleMinutes, string? actorName = null)
        => Task.FromResult(_initializer.ConfirmCheckoutPayment(queryCodeOrPlate, paymentMethod, customDurationHours, customOvertimeHours, evKwh, idleMinutes, actorName));

    // US28: Monthly Passes (with optional Voucher US37)
    public Task<(bool Ok, string Message, MonthlyPass? Pass)> RegisterMonthlyPassAsync(
        string customerName, string customerPhone, string licensePlate, string vehicleType, string slotCode, int months, string? voucherCode = null)
        => Task.FromResult(_initializer.RegisterMonthlyPass(customerName, customerPhone, licensePlate, vehicleType, slotCode, months, voucherCode));

    public Task<(bool Ok, string Message, MonthlyPass? Pass)> RenewMonthlyPassAsync(long passId, int addMonths, string? voucherCode = null)
        => Task.FromResult(_initializer.RenewMonthlyPass(passId, addMonths, voucherCode));

    // US14: Technician EV Chargers, Slot Maintenance & PCCC B1 (with checklist & proof photos)
    public Task<(bool Ok, string Message, EvCharger? Charger)> UpdateEvChargerAsync(long id, string status, string? notes, string? actorName = null, string? proofImage = null)
        => Task.FromResult(_initializer.UpdateEvCharger(id, status, notes, actorName, proofImage));

    public Task<(bool Ok, string Message, ParkingSlot? Slot)> ToggleSlotMaintenanceAsync(string slotCode, bool lockForMaintenance, string? actorName = null, string? proofImage = null, string? resolutionNote = null)
        => Task.FromResult(_initializer.ToggleSlotMaintenance(slotCode, lockForMaintenance, actorName, proofImage, resolutionNote));

    public Task<(bool Ok, string Message, PricingConfig Config, PcccInspectionReport? Report)> ConfirmPcccInspectionAsync(
        string? inspectorName, string? shiftWindow = null, List<string>? checklistItems = null, string? notes = null, string? proofImage = null)
        => Task.FromResult(_initializer.ConfirmPcccInspection(inspectorName, shiftWindow, checklistItems, notes, proofImage));

    public Task<(bool Ok, string Message, PcccInspectionReport? Report)> ApprovePcccReportAsync(long id, string? managerName, string? reviewNote)
        => Task.FromResult(_initializer.ApprovePcccReport(id, managerName, reviewNote));

    public Task<(bool Ok, string Message, MaintenanceProof? Proof)> ApproveMaintenanceProofAsync(long id, string? managerName)
        => Task.FromResult(_initializer.ApproveMaintenanceProof(id, managerName));

    // US15: Manager Incidents
    public Task<(bool Ok, string Message, IncidentReport? Incident)> CreateIncidentAsync(
        string slotCode, string zoneCode, string title, string severity, string assignedTo, string? assignedUsername = null, string? actorName = null)
        => Task.FromResult(_initializer.CreateIncident(slotCode, zoneCode, title, severity, assignedTo, assignedUsername, actorName));

    public Task<(bool Ok, string Message, IncidentReport? Incident)> ResolveIncidentAsync(
        long id, string? resolutionNote = null, string? proofImage = null, string? resolvedBy = null, bool requireProof = false)
        => Task.FromResult(_initializer.ResolveIncident(id, resolutionNote, proofImage, resolvedBy, requireProof));

    // US22, US23, US27: Admin Pricing/Zones & Accountant Excel
    public Task<(bool Ok, string Message, PricingConfig Config)> UpdatePricingConfigAsync(
        int? evKwhRate, int? chargerIdleFeePerMin, double? overtimeMultiplier, int? motorbikeBlockRate)
        => Task.FromResult(_initializer.UpdatePricingConfig(evKwhRate, chargerIdleFeePerMin, overtimeMultiplier, motorbikeBlockRate));

    public Task<(bool Ok, string Message, ParkingZone? Zone)> UpdateZoneInfoAsync(
        long id, int? hourlyRate, int? overnightRate, int? capacity, string? description, bool? isActive)
        => Task.FromResult(_initializer.UpdateZoneInfo(id, hourlyRate, overnightRate, capacity, description, isActive));

    public string BuildAccountantExcelReport(DateTime? fromDate, DateTime? toDate)
        => _initializer.BuildAccountantExcelReport(fromDate, toDate);

    // Sprint 4: Shift Handover 3-State (QR Ticketless, 3 real gate devices), Staff Shift Scheduling
    public Task<(bool Ok, string Message, ShiftHandover? Handover)> SubmitShiftHandoverAsync(
        string? submittedBy, string? submittedRole, string? notes,
        string? submittedUsername = null, string? shiftWindow = null,
        int? actualCashTotal = null, string? varianceReason = null,
        int? pettyCashHandover = null,
        bool? barrierOk = null, string? barrierNote = null,
        bool? qrScannerOk = null, string? qrScannerNote = null,
        bool? walkiePrinterOk = null, string? walkiePrinterNote = null)
        => Task.FromResult(_initializer.SubmitShiftHandover(
            submittedBy, submittedRole, notes, submittedUsername, shiftWindow,
            actualCashTotal, varianceReason, pettyCashHandover,
            barrierOk, barrierNote, qrScannerOk, qrScannerNote, walkiePrinterOk, walkiePrinterNote));

    public Task<(bool Ok, string Message, ShiftHandover? Handover)> AcknowledgeShiftHandoverAsync(long id, string? acknowledgedBy, string? acknowledgedUsername = null)
        => Task.FromResult(_initializer.AcknowledgeShiftHandover(id, acknowledgedBy, acknowledgedUsername));

    public Task<(bool Ok, string Message, ShiftHandover? Handover)> DisputeShiftHandoverAsync(long id, string? disputedBy, string? disputeReason, string? disputedUsername = null)
        => Task.FromResult(_initializer.DisputeShiftHandover(id, disputedBy, disputeReason, disputedUsername));

    public Task<(bool Ok, string Message, ShiftHandover? Handover)> ResolveDisputedHandoverAsync(long id, string? managerName, string? resolutionNote)
        => Task.FromResult(_initializer.ResolveDisputedHandover(id, managerName, resolutionNote));

    public Task<(bool Ok, string Message, ShiftHandover? Handover)> StartShiftWithoutHandoverAsync(
        string? staffUsername, string? staffName, int actualPettyCash,
        bool barrierOk, bool qrScannerOk, bool walkiePrinterOk,
        string? issueNotes, bool reportIncidentToManager)
        => Task.FromResult(_initializer.StartShiftWithoutHandover(
            staffUsername, staffName, actualPettyCash,
            barrierOk, qrScannerOk, walkiePrinterOk,
            issueNotes, reportIncidentToManager));

    public Task<(bool Ok, string Message, StaffShiftAssignment? Assignment)> UpsertShiftAssignmentAsync(
        long? id, string staffUsername, string shiftType, string assignedArea, string status, string? notes, string? actorName = null)
        => Task.FromResult(_initializer.UpsertShiftAssignment(id, staffUsername, shiftType, assignedArea, status, notes, actorName));

    public Task<(bool Ok, string Message)> DeleteShiftAssignmentAsync(long id)
        => Task.FromResult(_initializer.DeleteShiftAssignment(id));

    public Task<(bool Ok, string DetectedPlate, string StatusType, string TargetTab, string Message, string? TokenOrCode, string? SlotCode)> LookupPlateAlprAsync(string raw)
        => Task.FromResult(_initializer.LookupPlateAlpr(raw));

    public Task<(bool Ok, string Message, Voucher? Voucher)> CreateVoucherAsync(string code, string title, int discountPercent, string applicableTarget, int validDays)
        => Task.FromResult(_initializer.CreateVoucher(code, title, discountPercent, applicableTarget, validDays));

    public Task<(bool Ok, string Message, Voucher? Voucher)> ToggleVoucherAsync(long id)
        => Task.FromResult(_initializer.ToggleVoucher(id));

    public Task<(bool Ok, string Message, Voucher? Voucher)> ValidateVoucherAsync(string code, string? zoneCode)
        => Task.FromResult(_initializer.ValidateVoucher(code, zoneCode));

    public Task<(bool Ok, string Message, int ReleasedCount)> ReleaseNoShowBookingsAsync(string? actorName)
        => Task.FromResult(_initializer.ReleaseNoShowBookings(actorName));

    // US32: Users & 6 Roles
    public async Task<(bool Ok, string Message, User? User)> CreateUserAsync(
        string username, string fullName, string? phone, string? email, string role, string? password)
    {
        var res = _initializer.CreateUser(username, fullName, phone, email, role, password);
        if (res.Ok && res.User is not null)
        {
            _ = TryPostSupabaseAsync("app_users", new
            {
                username = res.User.Username,
                password_hash = res.User.PasswordHash,
                full_name = res.User.FullName,
                phone = res.User.Phone,
                email = res.User.Email,
                role = res.User.Role
            });
        }
        return await Task.FromResult(res);
    }

    public Task<(bool Ok, string Message, User? User)> UpdateUserRoleAndStatusAsync(
        long id, string? fullName, string? phone, string? role, string? status)
        => Task.FromResult(_initializer.UpdateUserRoleAndStatus(id, fullName, phone, role, status));

    public Task<(bool Ok, string Message)> DeleteUserAsync(long id)
        => Task.FromResult(_initializer.DeleteUser(id));

    private async Task TryPostSupabaseAsync(string table, object payload)
    {
        try
        {
            var json = JsonSerializer.Serialize(payload);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            await _httpClient.PostAsync(table, content);
        }
        catch { }
    }

    public async Task<SmartParkingViewModel> BuildViewModelAsync(string activeTab, string pageTitle, string pageSubtitle, string currentRole = "ADMIN")
    {
        return new SmartParkingViewModel
        {
            ActiveTab = activeTab,
            CurrentRole = currentRole,
            PageTitle = pageTitle,
            PageSubtitle = pageSubtitle,
            SupabaseProjectId = SupabaseProjectId,
            SupabaseUrl = SupabaseUrl,
            Zones = await GetZonesAsync(),
            Slots = await GetSlotsAsync(),
            Vehicles = await GetVehiclesAsync(),
            Bookings = await GetBookingsAsync(),
            Sessions = await GetSessionsAsync(),
            Users = await GetUsersAsync(),
            MonthlyPasses = await GetMonthlyPassesAsync(),
            Chargers = await GetChargersAsync(),
            Incidents = await GetIncidentsAsync(),
            AuditLogs = await GetAuditLogsAsync(),
            ShiftHandovers = await GetShiftHandoversAsync(),
            ShiftAssignments = await GetShiftAssignmentsAsync(),
            Vouchers = await GetVouchersAsync(),
            PcccReports = await GetPcccReportsAsync(),
            MaintenanceProofs = await GetMaintenanceProofsAsync(),
            Pricing = await GetPricingConfigAsync()
        };
    }
}
