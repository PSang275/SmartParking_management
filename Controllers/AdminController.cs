using System.Text;
using Microsoft.AspNetCore.Mvc;
using SmartParking_management.Data;

namespace SmartParking_management.Controllers;

public class AdminController(AppDbContext db) : Controller
{
    [HttpGet("/Admin")]
    [HttpGet("/Admin/Index")]
    public async Task<IActionResult> Index([FromQuery] string tab = "map")
    {
        var vm = await db.BuildViewModelAsync(
            activeTab: tab,
            pageTitle: "Trung tâm Giám sát Bãi xe 150 Ô",
            pageSubtitle: "Quản trị hệ thống, cấu hình bảng giá, phân khu và phân quyền 6 vai trò",
            currentRole: "ADMIN");
        return View("~/Views/Admin/Index.cshtml", vm);
    }

    // US14, US15, US24-27, US31: Không gian làm việc chuyên biệt theo từng Vai trò
    [HttpGet("/Workspace/{role}")]
    public async Task<IActionResult> RoleWorkspace(string role)
    {
        var normalized = (role ?? "MANAGER").Trim().ToUpperInvariant();
        if (normalized == "ADMIN") return Redirect("/Admin");
        if (normalized == "GATE_STAFF") return Redirect("/Gate");
        if (normalized == "CUSTOMER") return Redirect("/");

        var (title, subtitle) = normalized switch
        {
            "MANAGER" => ("Điều hành Ca trực & Phân công Nhân sự", "Phân chia ca làm theo khu vực, giám sát xe quá giờ, điều phối sự cố và xác nhận bàn giao ca"),
            "ACCOUNTANT" => ("Đối soát Tài chính & Báo cáo Doanh thu", "Tra cứu lọc lịch sử toàn bãi, đối soát chênh lệch tiền mặt theo ca, biểu đồ Chart.js, in hóa đơn PDF và xuất Excel"),
            "TECHNICIAN" => ("Kỹ thuật Trạm sạc VinFast & An toàn PCCC", "Bảo trì 12 trụ sạc Zone EV, khóa/mở ô hư hỏng và giám sát khóa an toàn PCCC tầng hầm B1"),
            _ => ("Không gian Vận hành Hệ thống", "Khung giao diện phân nhánh theo vai trò")
        };

        var vm = await db.BuildViewModelAsync(
            activeTab: "workspace",
            pageTitle: title,
            pageSubtitle: subtitle,
            currentRole: normalized);
        return View("~/Views/Admin/RoleWorkspace.cshtml", vm);
    }

    [HttpGet("/api/state")]
    public async Task<IActionResult> GetState()
    {
        var vm = await db.BuildViewModelAsync("map", "", "");
        return Json(new
        {
            serverBootId = db.ServerBootId,
            totalSlots = vm.TotalSlots,
            availableSlots = vm.AvailableSlots,
            busySlots = vm.BusySlots,
            maintenanceSlots = vm.MaintenanceSlots,
            totalRevenue = vm.TotalRevenue,
            zones = vm.Zones,
            slots = vm.Slots,
            vehicles = vm.Vehicles,
            bookings = vm.Bookings,
            sessions = vm.Sessions,
            users = vm.Users,
            monthlyPasses = vm.MonthlyPasses,
            chargers = vm.Chargers,
            incidents = vm.Incidents,
            auditLogs = vm.AuditLogs,
            shiftHandovers = vm.ShiftHandovers,
            shiftAssignments = vm.ShiftAssignments,
            vouchers = vm.Vouchers,
            pcccReports = vm.PcccReports,
            maintenanceProofs = vm.MaintenanceProofs,
            pricing = vm.Pricing
        });
    }

    // US05 & US06: Đăng ký & Quản lý phương tiện cá nhân
    [HttpPost("/api/vehicles")]
    public async Task<IActionResult> AddVehicle([FromBody] AddVehicleRequest req)
    {
        var (ok, message, vehicle) = await db.AddVehicleAsync(
            req.OwnerName ?? "Phạm Minh Khách",
            req.OwnerPhone,
            req.LicensePlate ?? "",
            req.VehicleType ?? "GAS_CAR",
            req.Brand,
            req.Color,
            req.IsDefault);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, vehicle });
    }

    [HttpPut("/api/vehicles/{id:long}")]
    public async Task<IActionResult> UpdateVehicle(long id, [FromBody] UpdateVehicleRequest req)
    {
        var (ok, message, vehicle) = await db.UpdateVehicleAsync(id, req.LicensePlate, req.VehicleType, req.Brand, req.Color, req.IsDefault);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, vehicle });
    }

    [HttpDelete("/api/vehicles/{id:long}")]
    public async Task<IActionResult> DeleteVehicle(long id)
    {
        var (ok, message) = await db.DeleteVehicleAsync(id);
        if (!ok) return NotFound(new { ok = false, message });
        return Ok(new { ok = true, message, id });
    }

    // US07, US08 & US18: Đặt chỗ, Sinh QR, Hủy & Gia hạn đặt chỗ
    [HttpPost("/api/bookings")]
    public async Task<IActionResult> CreateBooking([FromBody] CreateBookingRequest req)
    {
        var start = req.StartTime ?? DateTimeOffset.UtcNow.AddMinutes(15);
        var end = req.EndTime ?? start.AddHours(2);

        var (ok, message, booking) = await db.CreateBookingAsync(
            req.SlotCode ?? "", req.LicensePlate ?? "", req.VehicleType ?? "GAS_CAR",
            req.CustomerName ?? "Phạm Minh Khách", req.CustomerPhone, start, end);

        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, booking });
    }

    [HttpPost("/api/bookings/{id:long}/cancel")]
    public async Task<IActionResult> CancelBooking(long id)
    {
        var (ok, message, booking) = await db.CancelBookingAsync(id);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, booking });
    }

    [HttpPost("/api/bookings/{id:long}/extend")]
    public async Task<IActionResult> ExtendBooking(long id, [FromBody] ExtendBookingRequest req)
    {
        var (ok, message, booking) = await db.ExtendBookingAsync(id, req.AddHours);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, booking });
    }

    [HttpPost("/api/bookings/{id:long}/reassign-slot")]
    public async Task<IActionResult> ReassignBookingSlot(long id, [FromBody] ReassignSlotRequest? req)
    {
        var (ok, message, booking) = await db.ReassignBookingSlotAsync(id, req?.TargetSlotCode, req?.ActorName);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, booking });
    }

    // US09, US10, US11, US12: Trạm kiểm soát cổng (/Gate) — 100% QR Ticketless
    [HttpPost("/api/checkin-qr")]
    public async Task<IActionResult> CheckInQr([FromBody] CheckInQrRequest req)
    {
        var (ok, message, booking, session) = await db.CheckInBookingAsync(req.Query ?? "", req.IssuedCardUid, req.ActorName);
        if (!ok) return BadRequest(new { ok = false, message, booking, session });
        return Ok(new { ok = true, message, booking, session });
    }

    [HttpPost("/api/gate/rfid-tap")]
    public async Task<IActionResult> TapRfidCard([FromBody] RfidTapRequest req)
    {
        var res = await db.TapRfidCardAsync(req.CardUid ?? "");
        if (!res.Ok) return BadRequest(new { ok = false, action_type = res.ActionType, target_tab = res.TargetTab, message = res.Message });
        return Ok(new
        {
            ok = true,
            action_type = res.ActionType,
            target_tab = res.TargetTab,
            message = res.Message,
            token_or_card = res.TokenOrCard,
            slot_code = res.SlotCode,
            session = res.Session
        });
    }

    [HttpPost("/api/checkin-walkin")]
    public async Task<IActionResult> WalkInCheckIn([FromBody] WalkInCheckInRequest req)
    {
        var (ok, message, session) = await db.WalkInCheckInAsync(
            req.LicensePlate ?? "", req.VehicleType ?? "GAS_CAR", req.PreferredSlotCode, req.CustomerName, req.ActorName);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, session });
    }

    [HttpPost("/api/checkout-calculate")]
    public async Task<IActionResult> CalculateCheckout([FromBody] CalculateCheckoutRequest req)
    {
        var (ok, message, breakdown) = await db.CalculateCheckoutFeeAsync(
            req.Query ?? "", req.DurationHours, req.OvertimeHours, req.EvKwh, req.IdleMinutes);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, breakdown });
    }

    [HttpPost("/api/checkout-confirm")]
    public async Task<IActionResult> ConfirmCheckout([FromBody] ConfirmCheckoutRequest req)
    {
        var (ok, message, session) = await db.ConfirmCheckoutPaymentAsync(
            req.Query ?? "", req.PaymentMethod ?? "QR_TRANSFER", req.DurationHours, req.OvertimeHours, req.EvKwh, req.IdleMinutes, req.ActorName);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, session });
    }

    // US28: Gói vé tháng cố định chỗ
    [HttpGet("/api/monthly-passes")]
    public async Task<IActionResult> GetMonthlyPasses() => Ok(await db.GetMonthlyPassesAsync());

    [HttpPost("/api/monthly-passes")]
    public async Task<IActionResult> RegisterMonthlyPass([FromBody] RegisterMonthlyPassRequest req)
    {
        var (ok, message, pass) = await db.RegisterMonthlyPassAsync(
            req.CustomerName ?? "Phạm Minh Khách", req.CustomerPhone ?? "0906789012",
            req.LicensePlate ?? "", req.VehicleType ?? "GAS_CAR", req.SlotCode ?? "", req.Months, req.VoucherCode);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, pass });
    }

    [HttpPost("/api/monthly-passes/{id:long}/renew")]
    public async Task<IActionResult> RenewMonthlyPass(long id, [FromBody] RenewMonthlyPassRequest req)
    {
        var (ok, message, pass) = await db.RenewMonthlyPassAsync(id, req.AddMonths, req.VoucherCode);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, pass });
    }

    // US14: Kỹ thuật viên — Bảo trì 12 trụ sạc EV, khóa/mở ô & Checklist PCCC B1 có ảnh nghiệm thu
    [HttpPut("/api/technician/chargers/{id:long}")]
    public async Task<IActionResult> UpdateEvCharger(long id, [FromBody] UpdateChargerRequest req)
    {
        var (ok, message, charger) = await db.UpdateEvChargerAsync(id, req.Status ?? "ONLINE", req.Notes, req.ActorName, req.ProofImage);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, charger });
    }

    [HttpPut("/api/technician/slots/{slotCode}/maintenance")]
    public async Task<IActionResult> ToggleSlotMaintenance(string slotCode, [FromBody] ToggleMaintenanceRequest req)
    {
        var (ok, message, slot) = await db.ToggleSlotMaintenanceAsync(slotCode, req.LockForMaintenance, req.ActorName, req.ProofImage, req.ResolutionNote);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, slot });
    }

    [HttpPost("/api/technician/pccc-check")]
    public async Task<IActionResult> ConfirmPcccCheck([FromBody] ConfirmPcccRequest? req)
    {
        var (ok, message, config, report) = await db.ConfirmPcccInspectionAsync(
            req?.InspectorName, req?.ShiftWindow, req?.ChecklistItems, req?.Notes, req?.ProofImage);
        if (!ok) return BadRequest(new { ok = false, message, config });
        return Ok(new { ok = true, message, config, report });
    }

    [HttpPut("/api/manager/pccc-reports/{id:long}/approve")]
    public async Task<IActionResult> ApprovePcccReport(long id, [FromBody] ApprovePcccReportRequest? req)
    {
        var (ok, message, report) = await db.ApprovePcccReportAsync(id, req?.ManagerName, req?.ReviewNote);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, report });
    }

    [HttpPut("/api/manager/maintenance-proofs/{id:long}/approve")]
    public async Task<IActionResult> ApproveMaintenanceProof(long id, [FromBody] ApproveProofRequest? req)
    {
        var (ok, message, proof) = await db.ApproveMaintenanceProofAsync(id, req?.ManagerName);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, proof });
    }

    // US15: Quản lý ca — Điều phối sự cố liên kết nhân sự
    [HttpPost("/api/manager/incidents")]
    public async Task<IActionResult> CreateIncident([FromBody] CreateIncidentRequest req)
    {
        var (ok, message, incident) = await db.CreateIncidentAsync(
            req.SlotCode ?? "", req.ZoneCode ?? "ZONE-EV", req.Title ?? "", req.Severity ?? "MEDIUM", req.AssignedTo ?? "", req.AssignedUsername, req.ActorName);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, incident });
    }

    [HttpPut("/api/manager/incidents/{id:long}/resolve")]
    public async Task<IActionResult> ResolveIncident(long id, [FromBody] ResolveIncidentRequest? req = null)
    {
        var (ok, message, incident) = await db.ResolveIncidentAsync(
            id, req?.ResolutionNote, req?.ProofImage, req?.ResolvedBy, req?.RequireProof ?? false);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, incident });
    }

    // US22 & US23: Admin Cấu hình bảng giá kWh/phụ phí & cập nhật 4 phân khu
    [HttpPut("/api/admin/pricing")]
    public async Task<IActionResult> UpdatePricing([FromBody] UpdatePricingRequest req)
    {
        var (ok, message, config) = await db.UpdatePricingConfigAsync(
            req.EvKwhRate, req.ChargerIdleFeePerMin, req.OvertimeMultiplier, req.MotorbikeBlockRate);
        return Ok(new { ok, message, config });
    }

    [HttpPut("/api/admin/zones/{id:long}")]
    public async Task<IActionResult> UpdateZone(long id, [FromBody] UpdateZoneRequest req)
    {
        var (ok, message, zone) = await db.UpdateZoneInfoAsync(
            id, req.HourlyRate, req.OvernightRate, req.Capacity, req.Description, req.IsActive);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, zone });
    }

    // US27: Kế toán xuất báo cáo doanh thu Excel có kẻ khung, lọc theo kỳ & dòng tổng doanh thu
    [HttpGet("/api/accountant/export-excel")]
    [HttpGet("/api/accountant/export-csv")]
    public IActionResult ExportAccountantExcel([FromQuery] string? from = null, [FromQuery] string? to = null)
    {
        DateTime? fromDate = DateTime.TryParse(from, out var f) ? f.Date : null;
        DateTime? toDate = DateTime.TryParse(to, out var t) ? t.Date : null;

        var htmlExcel = db.BuildAccountantExcelReport(fromDate, toDate);
        var bom = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(htmlExcel);
        var bytes = new byte[bom.Length + body.Length];
        Buffer.BlockCopy(bom, 0, bytes, 0, bom.Length);
        Buffer.BlockCopy(body, 0, bytes, bom.Length, body.Length);

        var suffix = (fromDate, toDate) switch
        {
            (not null, not null) => $"{fromDate:yyyyMMdd}_{toDate:yyyyMMdd}",
            (not null, null) => $"Tu_{fromDate:yyyyMMdd}",
            (null, not null) => $"Den_{toDate:yyyyMMdd}",
            _ => DateTime.Now.ToString("yyyyMMdd")
        };

        return File(bytes, "application/vnd.ms-excel; charset=utf-8", $"BaoCaoDoanhThu_SmartPark_{suffix}.xls");
    }

    // US32: Quản lý danh sách tài khoản người dùng & phân quyền 6 vai trò (Chỉ 1 Admin)
    [HttpGet("/api/users")]
    public async Task<IActionResult> GetUsers() => Ok(await db.GetUsersAsync());

    [HttpPost("/api/users")]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest req)
    {
        var (ok, message, user) = await db.CreateUserAsync(
            req.Username ?? "", req.FullName ?? "", req.Phone, req.Email, req.Role ?? "CUSTOMER", req.Password);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, user });
    }

    [HttpPut("/api/users/{id:long}")]
    public async Task<IActionResult> UpdateUser(long id, [FromBody] UpdateUserRequest req)
    {
        var (ok, message, user) = await db.UpdateUserRoleAndStatusAsync(id, req.FullName, req.Phone, req.Role, req.Status);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, user });
    }

    [HttpDelete("/api/users/{id:long}")]
    public async Task<IActionResult> DeleteUser(long id)
    {
        var (ok, message) = await db.DeleteUserAsync(id);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, id });
    }

    // SPRINT 4: US35 Kiểm đếm & Bàn giao ca 3 trạng thái (Không thẻ từ, 3 thiết bị QR)
    [HttpPost("/api/shift-handovers")]
    public async Task<IActionResult> SubmitShiftHandover([FromBody] ShiftHandoverRequest? req)
    {
        req ??= new ShiftHandoverRequest();
        var (ok, message, handover) = await db.SubmitShiftHandoverAsync(
            req.SubmittedBy, req.SubmittedRole, req.Notes,
            req.SubmittedUsername, req.ShiftWindow,
            req.ActualCashTotal, req.VarianceReason, req.PettyCashHandover,
            req.BarrierOk, req.BarrierNote,
            req.QrScannerOk, req.QrScannerNote,
            req.WalkiePrinterOk, req.WalkiePrinterNote);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, handover });
    }

    [HttpPut("/api/shift-handovers/{id:long}/acknowledge")]
    public async Task<IActionResult> AcknowledgeShiftHandover(long id, [FromBody] AcknowledgeHandoverRequest? req)
    {
        var (ok, message, handover) = await db.AcknowledgeShiftHandoverAsync(id, req?.AcknowledgedBy, req?.AcknowledgedUsername);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, handover });
    }

    [HttpPut("/api/shift-handovers/{id:long}/dispute")]
    public async Task<IActionResult> DisputeShiftHandover(long id, [FromBody] DisputeHandoverRequest? req)
    {
        var (ok, message, handover) = await db.DisputeShiftHandoverAsync(id, req?.DisputedBy, req?.DisputeReason, req?.DisputedUsername);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, handover });
    }

    [HttpPut("/api/shift-handovers/{id:long}/resolve-dispute")]
    public async Task<IActionResult> ResolveDisputedHandover(long id, [FromBody] ResolveDisputeRequest? req)
    {
        var (ok, message, handover) = await db.ResolveDisputedHandoverAsync(id, req?.ManagerName, req?.ResolutionNote);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, handover });
    }

    [HttpPost("/api/gate/start-shift-no-handover")]
    public async Task<IActionResult> StartShiftWithoutHandover([FromBody] StartShiftNoHandoverRequest? req)
    {
        req ??= new StartShiftNoHandoverRequest();
        var (ok, message, handover) = await db.StartShiftWithoutHandoverAsync(
            req.StaffUsername, req.StaffName, req.ActualPettyCash,
            req.BarrierOk, req.QrScannerOk, req.WalkiePrinterOk,
            req.IssueNotes, req.ReportIncidentToManager);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, handover });
    }

    // QUẢN LÝ CA: Phân ca làm & Phân công khu vực trực cho Nhân sự bãi xe
    [HttpPost("/api/manager/shifts")]
    public async Task<IActionResult> CreateShiftAssignment([FromBody] UpsertShiftAssignmentRequest req)
    {
        var (ok, message, assignment) = await db.UpsertShiftAssignmentAsync(
            null, req.StaffUsername ?? "", req.ShiftType ?? "MORNING", req.AssignedArea ?? "GATE", req.Status ?? "ON_DUTY", req.Notes, req.ActorName);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, assignment });
    }

    [HttpPut("/api/manager/shifts/{id:long}")]
    public async Task<IActionResult> UpdateShiftAssignment(long id, [FromBody] UpsertShiftAssignmentRequest req)
    {
        var (ok, message, assignment) = await db.UpsertShiftAssignmentAsync(
            id, req.StaffUsername ?? "", req.ShiftType ?? "MORNING", req.AssignedArea ?? "GATE", req.Status ?? "ON_DUTY", req.Notes, req.ActorName);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, assignment });
    }

    [HttpDelete("/api/manager/shifts/{id:long}")]
    public async Task<IActionResult> DeleteShiftAssignment(long id)
    {
        var (ok, message) = await db.DeleteShiftAssignmentAsync(id);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, id });
    }

    // SPRINT 4: US36 ALPR Nhận diện biển số tự động tại cổng
    [HttpPost("/api/gate/alpr-lookup")]
    public async Task<IActionResult> LookupAlpr([FromBody] AlprLookupRequest req)
    {
        var res = await db.LookupPlateAlprAsync(req.RawInput ?? "");
        if (!res.Ok) return BadRequest(new { ok = false, message = res.Message });
        return Ok(new
        {
            ok = true,
            detected_plate = res.DetectedPlate,
            status_type = res.StatusType,
            target_tab = res.TargetTab,
            message = res.Message,
            token_or_code = res.TokenOrCode,
            slot_code = res.SlotCode
        });
    }

    // SPRINT 4: US37 Quản lý & Kiểm tra Mã Ưu đãi / Voucher
    [HttpPost("/api/admin/vouchers")]
    public async Task<IActionResult> CreateVoucher([FromBody] CreateVoucherRequest req)
    {
        var (ok, message, voucher) = await db.CreateVoucherAsync(req.Code ?? "", req.Title ?? "", req.DiscountPercent, req.ApplicableTarget ?? "ALL", req.ValidDays);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, voucher });
    }

    [HttpPut("/api/admin/vouchers/{id:long}/toggle")]
    public async Task<IActionResult> ToggleVoucher(long id)
    {
        var (ok, message, voucher) = await db.ToggleVoucherAsync(id);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, voucher });
    }

    [HttpPost("/api/vouchers/validate")]
    public async Task<IActionResult> ValidateVoucher([FromBody] ValidateVoucherRequest req)
    {
        var (ok, message, voucher) = await db.ValidateVoucherAsync(req.Code ?? "", req.ZoneCode);
        if (!ok) return BadRequest(new { ok = false, message });
        return Ok(new { ok = true, message, voucher });
    }

    // SPRINT 4: US38 Giải phóng ô đặt trước Quá hạn (No-show > 30 phút)
    [HttpPost("/api/manager/release-noshow")]
    public async Task<IActionResult> ReleaseNoShow([FromBody] ReleaseNoShowRequest? req)
    {
        var (ok, message, releasedCount) = await db.ReleaseNoShowBookingsAsync(req?.ActorName);
        return Ok(new { ok, message, released_count = releasedCount });
    }
}

public record AddVehicleRequest(string? OwnerName, string? OwnerPhone, string? LicensePlate, string? VehicleType, string? Brand, string? Color, bool IsDefault);
public record UpdateVehicleRequest(string? LicensePlate, string? VehicleType, string? Brand, string? Color, bool? IsDefault);
public record CreateBookingRequest(string? SlotCode, string? LicensePlate, string? VehicleType, string? CustomerName, string? CustomerPhone, DateTimeOffset? StartTime, DateTimeOffset? EndTime);
public record ExtendBookingRequest(int AddHours);
public record CheckInQrRequest(string? Query, string? IssuedCardUid = null, string? ActorName = null);
public record RfidTapRequest(string? CardUid);
public record WalkInCheckInRequest(string? LicensePlate, string? VehicleType, string? PreferredSlotCode, string? CustomerName, string? ActorName = null);
public record CalculateCheckoutRequest(string? Query, double? DurationHours, double? OvertimeHours, double? EvKwh, int? IdleMinutes);
public record ConfirmCheckoutRequest(string? Query, string? PaymentMethod, double? DurationHours, double? OvertimeHours, double? EvKwh, int? IdleMinutes, string? ActorName = null);
public record RegisterMonthlyPassRequest(string? CustomerName, string? CustomerPhone, string? LicensePlate, string? VehicleType, string? SlotCode, int Months, string? VoucherCode = null);
public record RenewMonthlyPassRequest(int AddMonths, string? VoucherCode = null);
public class UpdateChargerRequest
{
    public string? Status { get; set; }
    public string? Notes { get; set; }
    public string? ActorName { get; set; }
    public string? ProofImage { get; set; }
}
public class ToggleMaintenanceRequest
{
    public bool LockForMaintenance { get; set; }
    public string? ActorName { get; set; }
    public string? ProofImage { get; set; }
    public string? ResolutionNote { get; set; }
}
public class ConfirmPcccRequest
{
    public string? InspectorName { get; set; }
    public string? ShiftWindow { get; set; }
    public List<string>? ChecklistItems { get; set; }
    public string? Notes { get; set; }
    public string? ProofImage { get; set; }
}
public class ApprovePcccReportRequest
{
    public string? ManagerName { get; set; }
    public string? ReviewNote { get; set; }
}
public class ApproveProofRequest
{
    public string? ManagerName { get; set; }
}
public class ResolveIncidentRequest
{
    public string? ResolutionNote { get; set; }
    public string? ProofImage { get; set; }
    public string? ResolvedBy { get; set; }
    public bool RequireProof { get; set; }
}
public record CreateIncidentRequest(string? SlotCode, string? ZoneCode, string? Title, string? Severity, string? AssignedTo, string? AssignedUsername, string? ActorName = null);
public record UpdatePricingRequest(int? EvKwhRate, int? ChargerIdleFeePerMin, double? OvertimeMultiplier, int? MotorbikeBlockRate);
public record UpdateZoneRequest(int? HourlyRate, int? OvernightRate, int? Capacity, string? Description, bool? IsActive);
public record CreateUserRequest(string? Username, string? FullName, string? Phone, string? Email, string? Role, string? Password);
public record UpdateUserRequest(string? FullName, string? Phone, string? Role, string? Status);
public class ShiftHandoverRequest
{
    public string? SubmittedUsername { get; set; }
    public string? SubmittedBy { get; set; }
    public string? SubmittedRole { get; set; }
    public string? Notes { get; set; }
    public string? ShiftWindow { get; set; }
    public int? ActualCashTotal { get; set; }
    public string? VarianceReason { get; set; }
    public int? PettyCashHandover { get; set; }
    public bool? BarrierOk { get; set; }
    public string? BarrierNote { get; set; }
    public bool? QrScannerOk { get; set; }
    public string? QrScannerNote { get; set; }
    public bool? WalkiePrinterOk { get; set; }
    public string? WalkiePrinterNote { get; set; }
}
public class AcknowledgeHandoverRequest
{
    public string? AcknowledgedUsername { get; set; }
    public string? AcknowledgedBy { get; set; }
}
public class DisputeHandoverRequest
{
    public string? DisputedUsername { get; set; }
    public string? DisputedBy { get; set; }
    public string? DisputeReason { get; set; }
}
public class ResolveDisputeRequest
{
    public string? ManagerName { get; set; }
    public string? ResolutionNote { get; set; }
}
public class StartShiftNoHandoverRequest
{
    public string? StaffUsername { get; set; }
    public string? StaffName { get; set; }
    public int ActualPettyCash { get; set; } = 500000;
    public bool BarrierOk { get; set; } = true;
    public bool QrScannerOk { get; set; } = true;
    public bool WalkiePrinterOk { get; set; } = true;
    public string? IssueNotes { get; set; }
    public bool ReportIncidentToManager { get; set; }
}
public class ReassignSlotRequest
{
    public string? TargetSlotCode { get; set; }
    public string? ActorName { get; set; }
}
public class UpsertShiftAssignmentRequest
{
    public string? StaffUsername { get; set; }
    public string? ShiftType { get; set; }
    public string? AssignedArea { get; set; }
    public string? Status { get; set; }
    public string? Notes { get; set; }
    public string? ActorName { get; set; }
}
public record AlprLookupRequest(string? RawInput);
public record CreateVoucherRequest(string? Code, string? Title, int DiscountPercent, string? ApplicableTarget, int ValidDays);
public record ValidateVoucherRequest(string? Code, string? ZoneCode);
public record ReleaseNoShowRequest(string? ActorName);
