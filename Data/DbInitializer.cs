using System.Text;
using SmartParking_management.Models;

namespace SmartParking_management.Data;

public class DbInitializer
{
    public string ServerBootId { get; } = Guid.NewGuid().ToString("N")[..12];
    private readonly object _lock = new();
    private readonly List<ParkingZone> _zones;
    private readonly List<ParkingSlot> _slots;
    private readonly List<Vehicle> _vehicles;
    private readonly List<Booking> _bookings;
    private readonly List<ParkingSession> _sessions;
    private readonly List<User> _users;
    private readonly List<MonthlyPass> _monthlyPasses;
    private readonly List<EvCharger> _chargers;
    private readonly List<IncidentReport> _incidents;
    private readonly List<AuditLog> _auditLogs;
    private readonly List<ShiftHandover> _shiftHandovers;
    private readonly List<StaffShiftAssignment> _shiftAssignments;
    private readonly List<Voucher> _vouchers;
    private readonly List<PcccInspectionReport> _pcccReports;
    private readonly List<MaintenanceProof> _maintenanceProofs;
    private readonly PricingConfig _pricing;

    private long _nextVehicleId = 0;
    private long _nextBookingId = 0;
    private long _nextSessionId = 0;
    private long _nextUserId = 11;
    private long _nextPassId = 0;
    private long _nextIncidentId = 0;
    private long _nextAuditId = 0;
    private long _nextHandoverId = 0;
    private long _nextShiftAssignmentId = 8;
    private long _nextVoucherId = 2;
    private long _nextPcccReportId = 0;
    private long _nextMaintenanceProofId = 0;

    public DbInitializer()
    {
        _pricing = new PricingConfig();
        _zones = BuildInitialZones();
        _slots = BuildInitial150Slots();
        _vehicles = BuildInitialVehicles();
        _bookings = BuildInitialBookings(_slots);
        _sessions = BuildInitialSessions();
        _users = BuildInitialUsers();
        _monthlyPasses = BuildInitialMonthlyPasses();
        _chargers = BuildInitial12Chargers(_slots);
        _incidents = BuildInitialIncidents();
        _auditLogs = BuildInitialAuditLogs();
        _shiftHandovers = BuildInitialShiftHandovers();
        _shiftAssignments = BuildInitialShiftAssignments();
        _vouchers = BuildInitialVouchers();
        _pcccReports = BuildInitialPcccReports();
        _maintenanceProofs = BuildInitialMaintenanceProofs();
    }

    public List<ParkingZone> GetDefaultZones() { lock (_lock) return _zones.ToList(); }
    public List<ParkingSlot> GetDefaultSlots() { lock (_lock) { AutoExpireOverdueBookingsLocked(); return _slots.ToList(); } }
    public List<Vehicle> GetDefaultVehicles() { lock (_lock) return _vehicles.OrderByDescending(v => v.IsDefault).ThenByDescending(v => v.Id).ToList(); }
    public List<Booking> GetDefaultBookings() { lock (_lock) { AutoExpireOverdueBookingsLocked(); return _bookings.OrderByDescending(b => b.CreatedAt).ToList(); } }

    // Tự động hủy đơn đặt chỗ trước quá 15 phút so với giờ hẹn (Grace Period = 15p) -> EXPIRED & trả ô về AVAILABLE
    private int AutoExpireOverdueBookingsLocked()
    {
        var threshold = DateTimeOffset.UtcNow.AddMinutes(-15);
        var expired = _bookings.Where(b => b.Status == "RESERVED" && b.StartTime < threshold).ToList();
        if (expired.Count == 0) return 0;

        foreach (var bk in expired)
        {
            bk.Status = "EXPIRED";
            var slot = _slots.FirstOrDefault(s => s.SlotCode.Equals(bk.SlotCode, StringComparison.OrdinalIgnoreCase));
            if (slot is not null && slot.Status == "RESERVED" &&
                !_monthlyPasses.Any(m => m.Status == "ACTIVE" && m.SlotCode.Equals(slot.SlotCode, StringComparison.OrdinalIgnoreCase)))
            {
                slot.Status = "AVAILABLE";
                slot.CurrentPlate = null;
                slot.UpdatedAt = DateTimeOffset.UtcNow;
            }
            RecordAudit("Hệ thống SmartPark", "SYSTEM", "BOOKING", "Tự động hủy giữ chỗ quá hạn 15 phút", bk.SlotCode, $"Đơn {bk.BookingCode} ({bk.LicensePlate}) quá hạn 15p chưa Check-in → EXPIRED & trả ô trống");
        }
        return expired.Count;
    }
    public List<ParkingSession> GetDefaultSessions() { lock (_lock) return _sessions.OrderByDescending(s => s.CheckInTime).ToList(); }
    public List<User> GetDefaultUsers() { lock (_lock) return _users.OrderBy(u => u.Id).ToList(); }
    public List<MonthlyPass> GetDefaultMonthlyPasses() { lock (_lock) return _monthlyPasses.OrderByDescending(m => m.CreatedAt).ToList(); }
    public List<EvCharger> GetDefaultChargers() { lock (_lock) return _chargers.OrderBy(c => c.Id).ToList(); }
    public List<IncidentReport> GetDefaultIncidents() { lock (_lock) return _incidents.OrderByDescending(i => i.CreatedAt).ToList(); }
    public List<AuditLog> GetDefaultAuditLogs() { lock (_lock) return _auditLogs.OrderByDescending(a => a.Timestamp).Take(200).ToList(); }
    public List<ShiftHandover> GetDefaultShiftHandovers() { lock (_lock) return _shiftHandovers.OrderByDescending(h => h.CreatedAt).ToList(); }
    public List<StaffShiftAssignment> GetDefaultShiftAssignments() { lock (_lock) return _shiftAssignments.OrderBy(s => s.ShiftType == "MORNING" ? 1 : s.ShiftType == "AFTERNOON" ? 2 : 3).ThenBy(s => s.Id).ToList(); }
    public List<Voucher> GetDefaultVouchers() { lock (_lock) return _vouchers.OrderByDescending(v => v.IsActive).ThenBy(v => v.Id).ToList(); }
    public List<PcccInspectionReport> GetDefaultPcccReports() { lock (_lock) return _pcccReports.OrderByDescending(r => r.CreatedAt).ToList(); }
    public List<MaintenanceProof> GetDefaultMaintenanceProofs() { lock (_lock) return _maintenanceProofs.OrderByDescending(p => p.CreatedAt).ToList(); }

    private void RecordAudit(string actorName, string actorRole, string category, string action, string target, string details)
    {
        _auditLogs.Insert(0, new AuditLog
        {
            Id = ++_nextAuditId,
            Timestamp = DateTimeOffset.UtcNow,
            ActorName = string.IsNullOrWhiteSpace(actorName) ? "Hệ thống SmartPark" : actorName.Trim(),
            ActorRole = string.IsNullOrWhiteSpace(actorRole) ? "SYSTEM" : actorRole.Trim().ToUpperInvariant(),
            Category = category,
            Action = action,
            Target = target,
            Details = details
        });
    }
    public PricingConfig GetPricingConfig()
    {
        lock (_lock)
        {
            return new PricingConfig
            {
                EvKwhRate = _pricing.EvKwhRate,
                ChargerIdleFeePerMin = _pricing.ChargerIdleFeePerMin,
                ChargerIdleGraceMinutes = _pricing.ChargerIdleGraceMinutes,
                OvertimeMultiplier = _pricing.OvertimeMultiplier,
                OvertimeGraceMinutes = _pricing.OvertimeGraceMinutes,
                MotorbikeBlockRate = _pricing.MotorbikeBlockRate,
                PcccBasementEvLock = true,
                LastPcccCheckTime = _pricing.LastPcccCheckTime,
                LastPcccInspector = _pricing.LastPcccInspector
            };
        }
    }

    private static string GetRequiredVehicleTypeForSlot(string slotCode)
    {
        var code = (slotCode ?? "").Trim().ToUpperInvariant();
        bool isEv = code.StartsWith("EV-");
        bool isBike = code.Contains("-X");
        if (isEv) return isBike ? "EV_BIKE" : "EV_CAR";
        return isBike ? "GAS_BIKE" : "GAS_CAR";
    }

    private static string GetVehicleTypeLabel(string? vt) => (vt ?? "").ToUpperInvariant() switch
    {
        "EV_CAR" => "Ô tô điện",
        "EV_BIKE" => "Xe máy điện",
        "GAS_CAR" => "Ô tô xăng",
        "GAS_BIKE" => "Xe máy xăng",
        _ => vt ?? ""
    };

    // =========================================================================
    // US05 & US06 (Tiendat264): Đăng ký & Quản lý danh sách phương tiện cá nhân
    // =========================================================================
    public (bool Ok, string Message, Vehicle? Vehicle) AddVehicle(
        string ownerName,
        string? ownerPhone,
        string licensePlate,
        string vehicleType,
        string? brand,
        string? color,
        bool isDefault)
    {
        lock (_lock)
        {
            var cleanPlate = (licensePlate ?? "").Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(cleanPlate) || cleanPlate.Length < 5)
                return (false, "Biển số xe không hợp lệ (ví dụ: 51K-888.99 hoặc 59X3-678.90).", null);

            if (_vehicles.Any(v => v.LicensePlate.Equals(cleanPlate, StringComparison.OrdinalIgnoreCase)))
                return (false, $"Biển số {cleanPlate} đã tồn tại trong danh sách phương tiện.", null);

            if (isDefault)
            {
                foreach (var ex in _vehicles.Where(v => v.OwnerName.Equals(ownerName.Trim(), StringComparison.OrdinalIgnoreCase)))
                    ex.IsDefault = false;
            }

            var v = new Vehicle
            {
                Id = ++_nextVehicleId,
                OwnerName = string.IsNullOrWhiteSpace(ownerName) ? "Phạm Minh Khách" : ownerName.Trim(),
                OwnerPhone = string.IsNullOrWhiteSpace(ownerPhone) ? "0906789012" : ownerPhone.Trim(),
                LicensePlate = cleanPlate,
                VehicleType = string.IsNullOrWhiteSpace(vehicleType) ? "GAS_CAR" : vehicleType.Trim().ToUpperInvariant(),
                Brand = string.IsNullOrWhiteSpace(brand) ? "Chưa cập nhật" : brand.Trim(),
                Color = string.IsNullOrWhiteSpace(color) ? "Trắng" : color.Trim(),
                IsDefault = isDefault,
                CreatedAt = DateTimeOffset.UtcNow
            };

            _vehicles.Insert(0, v);
            return (true, $"Đã đăng ký phương tiện {cleanPlate} thành công.", v);
        }
    }

    public (bool Ok, string Message, Vehicle? Vehicle) UpdateVehicle(
        long id,
        string? licensePlate,
        string? vehicleType,
        string? brand,
        string? color,
        bool? isDefault)
    {
        lock (_lock)
        {
            var v = _vehicles.FirstOrDefault(x => x.Id == id);
            if (v is null) return (false, "Không tìm thấy phương tiện cần cập nhật.", null);

            if (!string.IsNullOrWhiteSpace(licensePlate))
            {
                var cleanPlate = licensePlate.Trim().ToUpperInvariant();
                if (_vehicles.Any(x => x.Id != id && x.LicensePlate.Equals(cleanPlate, StringComparison.OrdinalIgnoreCase)))
                    return (false, $"Biển số {cleanPlate} đã được đăng ký cho xe khác.", null);
                v.LicensePlate = cleanPlate;
            }
            if (!string.IsNullOrWhiteSpace(vehicleType)) v.VehicleType = vehicleType.Trim().ToUpperInvariant();
            if (!string.IsNullOrWhiteSpace(brand)) v.Brand = brand.Trim();
            if (!string.IsNullOrWhiteSpace(color)) v.Color = color.Trim();
            if (isDefault.HasValue) v.IsDefault = isDefault.Value;

            return (true, $"Đã cập nhật thông tin xe {v.LicensePlate}.", v);
        }
    }

    public (bool Ok, string Message) DeleteVehicle(long id)
    {
        lock (_lock)
        {
            var found = _vehicles.FirstOrDefault(v => v.Id == id);
            if (found is null) return (false, "Không tìm thấy phương tiện cần xóa.");
            _vehicles.Remove(found);
            return (true, $"Đã xóa phương tiện biển số {found.LicensePlate}.");
        }
    }

    // =========================================================================
    // US07 & US08 (PSang275): Đặt chỗ trực tuyến chống trùng lịch + PCCC B1 + QR
    // =========================================================================
    public (bool Ok, string Message, Booking? Booking) CreateBooking(
        string slotCode,
        string licensePlate,
        string vehicleType,
        string customerName,
        string? customerPhone,
        DateTimeOffset startTime,
        DateTimeOffset endTime)
    {
        lock (_lock)
        {
            AutoExpireOverdueBookingsLocked();
            var cleanSlot = (slotCode ?? "").Trim().ToUpperInvariant();
            var cleanPlate = (licensePlate ?? "").Trim().ToUpperInvariant();

            if (string.IsNullOrWhiteSpace(cleanPlate) || cleanPlate.Length < 5)
                return (false, "Vui lòng nhập biển số xe hợp lệ (ví dụ: 51K-888.99 hoặc 59X3-678.90).", null);

            var slot = _slots.FirstOrDefault(s => s.SlotCode.Equals(cleanSlot, StringComparison.OrdinalIgnoreCase));
            if (slot is null) return (false, $"Không tìm thấy vị trí ô đỗ {cleanSlot}.", null);

            var zone = _zones.FirstOrDefault(z => z.Id == slot.ZoneId);
            if (zone is not null && !zone.IsActive)
                return (false, $"Phân khu {zone.ZoneCode} hiện đang tạm ngưng tiếp nhận đặt chỗ.", null);

            if (slot.Status == "MAINTENANCE")
                return (false, $"Ô đỗ {slot.SlotCode} đang được kỹ thuật viên khóa bảo trì.", null);

            bool isEv = vehicleType is "EV_CAR" or "EV_BIKE";
            if (slot.ZoneId == 3 && isEv)
                return (false, "Khóa an toàn PCCC: Tầng hầm B1 (Zone TH) chỉ nhận xe xăng, không nhận phương tiện xe điện.", null);

            var requiredVt = GetRequiredVehicleTypeForSlot(slot.SlotCode);
            var cleanVt = (vehicleType ?? "").Trim().ToUpperInvariant();
            if (!string.IsNullOrWhiteSpace(cleanVt) && cleanVt != requiredVt)
                return (false, $"Vị trí {slot.SlotCode} chỉ dành riêng cho {GetVehicleTypeLabel(requiredVt)}, không tương thích với {GetVehicleTypeLabel(cleanVt)}.", null);

            if (startTime < DateTimeOffset.UtcNow.AddMinutes(-5))
                return (false, "Giờ vào dự kiến không được nằm trong quá khứ. Vui lòng chọn thời điểm hiện tại hoặc tương lai.", null);

            if (endTime <= startTime)
                return (false, "Thời gian kết thúc (Giờ ra dự kiến) phải lớn hơn Giờ vào dự kiến.", null);

            var durationMins = (endTime - startTime).TotalMinutes;
            if (durationMins < 30)
                return (false, "Thời lượng đặt chỗ tối thiểu là 30 phút.", null);
            if (durationMins > 72 * 60)
                return (false, "Thời lượng đặt chỗ theo lượt tối đa là 72 giờ. Quý khách gửi dài ngày vui lòng chọn Gói vé tháng.", null);

            if (_monthlyPasses.Any(m => m.Status == "ACTIVE" && m.SlotCode.Equals(cleanSlot, StringComparison.OrdinalIgnoreCase)))
                return (false, $"Ô đỗ {cleanSlot} đã được khóa cố định cho khách hàng đăng ký gói vé tháng.", null);

            var conflictOnSlot = _bookings.FirstOrDefault(b =>
                b.Status is "RESERVED" or "CHECKED_IN" &&
                b.SlotCode.Equals(cleanSlot, StringComparison.OrdinalIgnoreCase) &&
                startTime < b.EndTime && endTime > b.StartTime);

            if (conflictOnSlot is not null || slot.Status != "AVAILABLE")
                return (false, $"Chống trùng lịch: Ô đỗ {slot.SlotCode} đã có lịch đặt hoặc đang có xe trong khung giờ này. Vui lòng chọn ô trống khác.", null);

            var conflictOnPlate = _bookings.FirstOrDefault(b =>
                b.Status is "RESERVED" or "CHECKED_IN" &&
                b.LicensePlate.Equals(cleanPlate, StringComparison.OrdinalIgnoreCase) &&
                startTime < b.EndTime && endTime > b.StartTime);

            if (conflictOnPlate is not null)
                return (false, $"Biển số {cleanPlate} đã có vé đặt trước ({conflictOnPlate.BookingCode}) tại ô {conflictOnPlate.SlotCode} trong cùng khung giờ.", null);

            var activeSessionOnPlate = _sessions.FirstOrDefault(s =>
                s.Status == "ACTIVE" &&
                s.LicensePlate.Equals(cleanPlate, StringComparison.OrdinalIgnoreCase));
            if (activeSessionOnPlate is not null)
                return (false, $"Biển số {cleanPlate} hiện đang gửi trong bãi tại ô {activeSessionOnPlate.SlotCode}. Vui lòng Check-out trước khi đặt chỗ mới.", null);

            var datePart = DateTime.Now.ToString("yyMMdd");
            var randPart = Guid.NewGuid().ToString("N")[..4].ToUpperInvariant();
            var bookingCode = $"QR-BK-{datePart}-{randPart}";
            var normalizedDbType = (cleanVt.Contains("BIKE") || slot.VehicleType == "MOTORBIKE") ? "MOTORBIKE" : "CAR";

            var booking = new Booking
            {
                Id = ++_nextBookingId,
                BookingCode = bookingCode,
                CustomerName = string.IsNullOrWhiteSpace(customerName) ? "Phạm Minh Khách" : customerName.Trim(),
                CustomerPhone = string.IsNullOrWhiteSpace(customerPhone) ? "0906789012" : customerPhone.Trim(),
                LicensePlate = cleanPlate,
                VehicleType = normalizedDbType,
                SlotId = slot.Id,
                SlotCode = slot.SlotCode,
                StartTime = startTime,
                EndTime = endTime,
                Status = "RESERVED",
                CreatedAt = DateTimeOffset.UtcNow
            };

            slot.Status = "RESERVED";
            slot.CurrentPlate = cleanPlate;
            slot.UpdatedAt = DateTimeOffset.UtcNow;

            _bookings.Insert(0, booking);
            RecordAudit(booking.CustomerName, "CUSTOMER", "BOOKING", "Đặt chỗ trực tuyến", booking.SlotCode, $"Mã {bookingCode} • Xe {cleanPlate}");
            return (true, $"Đặt chỗ thành công tại ô {slot.SlotCode}. Mã vé QR: {bookingCode}", booking);
        }
    }

    // =========================================================================
    // US18 (vovietthang11-ops): Hủy & gia hạn lịch đặt chỗ trước giờ hẹn
    // =========================================================================
    public (bool Ok, string Message, Booking? Booking) CancelBooking(long bookingId)
    {
        lock (_lock)
        {
            var bk = _bookings.FirstOrDefault(b => b.Id == bookingId);
            if (bk is null) return (false, "Không tìm thấy đơn đặt chỗ.", null);
            if (bk.Status != "RESERVED")
                return (false, $"Chỉ có thể hủy đơn đang ở trạng thái chờ (RESERVED). Trạng thái hiện tại: {bk.Status}.", bk);

            bk.Status = "CANCELLED";
            var slot = _slots.FirstOrDefault(s => s.SlotCode.Equals(bk.SlotCode, StringComparison.OrdinalIgnoreCase));
            if (slot is not null && slot.Status == "RESERVED" &&
                !_monthlyPasses.Any(m => m.Status == "ACTIVE" && m.SlotCode.Equals(slot.SlotCode, StringComparison.OrdinalIgnoreCase)))
            {
                slot.Status = "AVAILABLE";
                slot.CurrentPlate = null;
                slot.UpdatedAt = DateTimeOffset.UtcNow;
            }
            RecordAudit(bk.CustomerName, "CUSTOMER", "BOOKING", "Hủy lịch đặt chỗ", bk.SlotCode, $"Hủy mã {bk.BookingCode} • Giải phóng ô về trống");
            return (true, $"Đã hủy lịch đặt chỗ {bk.BookingCode} và trả ô {bk.SlotCode} về trạng thái trống.", bk);
        }
    }

    public (bool Ok, string Message, Booking? Booking) ExtendBooking(long bookingId, int addHours)
    {
        lock (_lock)
        {
            var bk = _bookings.FirstOrDefault(b => b.Id == bookingId);
            if (bk is null) return (false, "Không tìm thấy đơn đặt chỗ.", null);
            if (bk.Status is not ("RESERVED" or "CHECKED_IN"))
                return (false, "Không thể gia hạn đơn đã hoàn tất hoặc đã hủy.", bk);

            int hours = Math.Clamp(addHours, 1, 24);
            var proposedEnd = bk.EndTime.AddHours(hours);

            var overlap = _bookings.FirstOrDefault(other =>
                other.Id != bk.Id &&
                other.Status is "RESERVED" or "CHECKED_IN" &&
                other.SlotCode.Equals(bk.SlotCode, StringComparison.OrdinalIgnoreCase) &&
                bk.EndTime < other.EndTime && proposedEnd > other.StartTime);

            if (overlap is not null)
                return (false, $"Không thể gia hạn vì ô {bk.SlotCode} đã có lịch kế tiếp ({overlap.BookingCode}).", bk);

            bk.EndTime = proposedEnd;
            return (true, $"Đã gia hạn đơn {bk.BookingCode} (Ô {bk.SlotCode}) thêm {hours} giờ.", bk);
        }
    }

    // =========================================================================
    // US09 (Tiendat264): Check-in QR Ticketless (Không phát thẻ từ cho khách đặt trước & vé tháng)
    // Edge Cases: Auto-expire trễ >15p, chặn vào sớm >15p, chống dùng lại QR đã CHECKED_IN
    // =========================================================================
    public (bool Ok, string Message, Booking? Booking, ParkingSession? Session) CheckInBooking(string queryCodeOrPlate, string? issuedCardUid = null, string? actorName = null)
    {
        lock (_lock)
        {
            AutoExpireOverdueBookingsLocked();
            var actor = string.IsNullOrWhiteSpace(actorName) ? "Đoàn Tiến Đạt" : actorName.Trim();
            var q = (queryCodeOrPlate ?? "").Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(q))
                return (false, "Vui lòng quét mã QR hoặc nhập mã đặt chỗ / biển số để Check-in.", null, null);

            // 1. Kiểm tra Gói Vé tháng (QR Ticketless: Quét QR Vé tháng hoặc ALPR biển số vào thẳng ô cố định, phí đỗ 0đ)
            var mp = _monthlyPasses.FirstOrDefault(m =>
                m.Status == "ACTIVE" &&
                (m.PassCode.Equals(q, StringComparison.OrdinalIgnoreCase) ||
                 (!string.IsNullOrWhiteSpace(m.CardUid) && m.CardUid.Equals(q, StringComparison.OrdinalIgnoreCase)) ||
                 m.LicensePlate.Equals(q, StringComparison.OrdinalIgnoreCase) ||
                 m.SlotCode.Equals(q, StringComparison.OrdinalIgnoreCase)));

            if (mp is not null)
            {
                if (mp.EndDate < DateTimeOffset.UtcNow)
                    return (false, $"Gói vé tháng {mp.PassCode} ({mp.LicensePlate}) đã hết hạn ngày {mp.EndDate.ToLocalTime():dd/MM/yyyy}. Vui lòng gia hạn trước khi vào bãi.", null, null);

                var existingActiveMp = _sessions.FirstOrDefault(s =>
                    s.Status == "ACTIVE" &&
                    (s.SlotCode.Equals(mp.SlotCode, StringComparison.OrdinalIgnoreCase) ||
                     s.LicensePlate.Equals(mp.LicensePlate, StringComparison.OrdinalIgnoreCase)));
                if (existingActiveMp is not null)
                    return (false, $"Chống dùng lại QR: Xe vé tháng {mp.LicensePlate} hiện đã vào bãi tại ô {mp.SlotCode}. Vui lòng quét lại QR ở làn ra để Check-out.", null, existingActiveMp);

                var mpSlot = _slots.FirstOrDefault(s => s.SlotCode.Equals(mp.SlotCode, StringComparison.OrdinalIgnoreCase));
                if (mpSlot is not null)
                {
                    mpSlot.Status = "OCCUPIED";
                    mpSlot.CurrentPlate = mp.LicensePlate;
                    mpSlot.UpdatedAt = DateTimeOffset.UtcNow;
                }

                var dbType = mp.VehicleType.Contains("BIKE", StringComparison.OrdinalIgnoreCase) ? "MOTORBIKE" : "CAR";
                var mpSession = new ParkingSession
                {
                    Id = ++_nextSessionId,
                    QrToken = mp.PassCode,
                    CardUid = null,
                    IsMonthlyPass = true,
                    BookingId = null,
                    SlotId = mpSlot?.Id ?? 1,
                    SlotCode = mp.SlotCode,
                    LicensePlate = mp.LicensePlate,
                    VehicleType = dbType,
                    CustomerName = mp.CustomerName,
                    CheckInTime = DateTimeOffset.UtcNow,
                    Status = "ACTIVE",
                    PaymentMethod = "MONTHLY_PASS",
                    Notes = $"QR Ticketless Vé tháng ({mp.PassCode}) vào ô cố định {mp.SlotCode}"
                };

                _sessions.Insert(0, mpSession);
                RecordAudit(actor, "GATE_STAFF", "GATE", "QR Check-in Vé tháng", mp.SlotCode, $"Xe {mp.LicensePlate} • Mã QR {mp.PassCode} (Ticketless)");
                return (true, $"Check-in QR Vé tháng thành công! Mở Barie cho xe {mp.LicensePlate} vào ô cố định {mp.SlotCode} (Ticketless — Không cần thẻ từ, phí đỗ 0đ).", null, mpSession);
            }

            // 2. Kiểm tra Lịch đặt chỗ trước (QR Booking Ticketless: Vào bằng QR -> Ra bằng chính QR đó)
            var bk = _bookings.FirstOrDefault(b =>
                b.Status == "RESERVED" &&
                (b.BookingCode.Equals(q, StringComparison.OrdinalIgnoreCase) ||
                 b.LicensePlate.Equals(q, StringComparison.OrdinalIgnoreCase) ||
                 b.SlotCode.Equals(q, StringComparison.OrdinalIgnoreCase)));

            if (bk is null)
            {
                // Chống chụp màn hình / dùng lại mã QR đã CHECKED_IN
                var checkedIn = _bookings.FirstOrDefault(b =>
                    b.Status == "CHECKED_IN" &&
                    (b.BookingCode.Equals(q, StringComparison.OrdinalIgnoreCase) ||
                     b.LicensePlate.Equals(q, StringComparison.OrdinalIgnoreCase)));
                if (checkedIn is not null)
                    return (false, $"Chống dùng lại mã QR: Vé {checkedIn.BookingCode} ({checkedIn.LicensePlate}) đã Check-in vào ô {checkedIn.SlotCode}, không thể dùng lại cho xe khác. Khi ra vui lòng quét ở tab Check-out!", checkedIn, null);

                // Báo rõ nếu đơn đã tự động hủy EXPIRED quá 15 phút
                var expiredBk = _bookings.FirstOrDefault(b =>
                    b.Status == "EXPIRED" &&
                    (b.BookingCode.Equals(q, StringComparison.OrdinalIgnoreCase) ||
                     b.LicensePlate.Equals(q, StringComparison.OrdinalIgnoreCase)));
                if (expiredBk is not null)
                    return (false, $"Đơn đặt chỗ {expiredBk.BookingCode} ({expiredBk.LicensePlate}) đã tự động hết hạn (EXPIRED) do trễ quá 15 phút so với giờ hẹn. Vui lòng tiếp nhận theo luồng Khách vãng lai.", expiredBk, null);

                return (false, $"Không tìm thấy lịch đặt trước hoặc vé tháng đang chờ Check-in khớp với mã \"{q}\".", null, null);
            }

            // Chặn Check-in quá sớm (> 15 phút trước giờ hẹn)
            var now = DateTimeOffset.UtcNow;
            var earliestAllowed = bk.StartTime.AddMinutes(-15);
            if (now < earliestAllowed)
            {
                return (false, $"Chưa đến giờ Check-in: Vé {bk.BookingCode} hẹn vào lúc {bk.StartTime.ToLocalTime():HH:mm dd/MM}, chỉ cho phép vào sớm tối đa 15 phút (mở từ {earliestAllowed.ToLocalTime():HH:mm}).", bk, null);
            }

            bk.Status = "CHECKED_IN";
            bk.CardUid = null;

            var slot = _slots.FirstOrDefault(s => s.SlotCode.Equals(bk.SlotCode, StringComparison.OrdinalIgnoreCase));
            if (slot is not null)
            {
                slot.Status = "OCCUPIED";
                slot.CurrentPlate = bk.LicensePlate;
                slot.UpdatedAt = now;
            }

            var session = new ParkingSession
            {
                Id = ++_nextSessionId,
                QrToken = bk.BookingCode,
                CardUid = null,
                IsMonthlyPass = false,
                BookingId = bk.Id,
                SlotId = bk.SlotId,
                SlotCode = bk.SlotCode,
                LicensePlate = bk.LicensePlate,
                VehicleType = bk.VehicleType,
                CustomerName = bk.CustomerName,
                CheckInTime = now,
                Status = "ACTIVE",
                PaymentMethod = "PENDING",
                Notes = $"QR Ticketless đặt trước ({bk.BookingCode}) — Quét lại chính mã QR này khi ra cổng"
            };

            _sessions.Insert(0, session);
            RecordAudit(actor, "GATE_STAFF", "GATE", "QR Check-in đặt trước (Ticketless)", bk.SlotCode, $"Xe {bk.LicensePlate} • Vé {bk.BookingCode} • Mở Barie không phát thẻ");
            return (true, $"Check-in QR thành công! Mở Barie cho xe {bk.LicensePlate} vào ô {bk.SlotCode} (Ticketless — lúc ra quét lại chính mã {bk.BookingCode} để tính phí).", bk, session);
        }
    }

    // Edge Case: Đổi sang ô trống khác cùng phân khu & loại xe nếu ô đặt trước bị xe vãng lai đỗ nhầm
    public (bool Ok, string Message, Booking? Booking) ReassignBookingSlot(long bookingId, string? targetSlotCode = null, string? actorName = null)
    {
        lock (_lock)
        {
            AutoExpireOverdueBookingsLocked();
            var actor = string.IsNullOrWhiteSpace(actorName) ? "Đoàn Tiến Đạt" : actorName.Trim();
            var bk = _bookings.FirstOrDefault(b => b.Id == bookingId && b.Status == "RESERVED");
            if (bk is null) return (false, "Chỉ có thể đổi ô cho đơn đặt chỗ đang ở trạng thái chờ Check-in (RESERVED).", null);

            var oldSlot = _slots.FirstOrDefault(s => s.SlotCode.Equals(bk.SlotCode, StringComparison.OrdinalIgnoreCase));
            if (oldSlot is null) return (false, "Không tìm thấy ô cũ của đơn đặt chỗ.", bk);

            ParkingSlot? newSlot = null;
            if (!string.IsNullOrWhiteSpace(targetSlotCode))
            {
                newSlot = _slots.FirstOrDefault(s =>
                    s.SlotCode.Equals(targetSlotCode.Trim(), StringComparison.OrdinalIgnoreCase) &&
                    s.Status == "AVAILABLE" &&
                    s.ZoneId == oldSlot.ZoneId &&
                    s.VehicleType == oldSlot.VehicleType);
            }
            newSlot ??= _slots.FirstOrDefault(s =>
                s.Status == "AVAILABLE" &&
                s.ZoneId == oldSlot.ZoneId &&
                s.VehicleType == oldSlot.VehicleType &&
                !s.SlotCode.Equals(oldSlot.SlotCode, StringComparison.OrdinalIgnoreCase));

            if (newSlot is null)
                return (false, $"Phân khu hiện không còn ô trống cùng loại để điều chuyển thay cho ô {oldSlot.SlotCode}.", bk);

            var oldCode = oldSlot.SlotCode;
            if (oldSlot.Status == "RESERVED" && !_monthlyPasses.Any(m => m.Status == "ACTIVE" && m.SlotCode.Equals(oldSlot.SlotCode, StringComparison.OrdinalIgnoreCase)))
            {
                oldSlot.Status = "AVAILABLE";
                oldSlot.CurrentPlate = null;
                oldSlot.UpdatedAt = DateTimeOffset.UtcNow;
            }

            newSlot.Status = "RESERVED";
            newSlot.CurrentPlate = bk.LicensePlate;
            newSlot.UpdatedAt = DateTimeOffset.UtcNow;

            bk.SlotId = newSlot.Id;
            bk.SlotCode = newSlot.SlotCode;

            RecordAudit(actor, "GATE_STAFF", "BOOKING", "Đổi ô thay thế (xử lý đỗ nhầm)", newSlot.SlotCode, $"Chuyển đơn {bk.BookingCode} ({bk.LicensePlate}) từ ô {oldCode} → {newSlot.SlotCode}");
            return (true, $"Đã điều chuyển đơn {bk.BookingCode} ({bk.LicensePlate}) từ ô {oldCode} sang ô trống {newSlot.SlotCode}.", bk);
        }
    }

    // Hỗ trợ giữ tương thích API /api/gate/rfid-tap cho thẻ vãng lai CARD-...
    public (bool Ok, string ActionType, string TargetTab, string Message, string? TokenOrCard, string? SlotCode, ParkingSession? Session) TapRfidCard(string rawCardOrQuery)
    {
        lock (_lock)
        {
            var q = (rawCardOrQuery ?? "").Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(q))
                return (false, "INVALID", "checkout", "Vui lòng quét mã QR hoặc thẻ vãng lai.", null, null, null);

            var activeSess = _sessions.FirstOrDefault(s =>
                s.Status == "ACTIVE" &&
                ((!string.IsNullOrWhiteSpace(s.CardUid) && s.CardUid.Equals(q, StringComparison.OrdinalIgnoreCase)) ||
                 s.QrToken.Equals(q, StringComparison.OrdinalIgnoreCase) ||
                 s.LicensePlate.Equals(q, StringComparison.OrdinalIgnoreCase)));
            if (activeSess is not null)
            {
                return (true, "CHECKOUT", "checkout",
                    $"Nhận diện xe {activeSess.LicensePlate} (Ô {activeSess.SlotCode}) đang ra cổng → Mở bảng tính phí Check-out.",
                    activeSess.CardUid ?? activeSess.QrToken, activeSess.SlotCode, activeSess);
            }
        }

        var res = CheckInBooking(rawCardOrQuery ?? "");
        if (res.Ok && res.Session is not null)
        {
            return (true, "CHECKIN", "checkin-qr", res.Message, res.Session.QrToken, res.Session.SlotCode, res.Session);
        }
        return (false, "NOT_FOUND", "checkin-qr", res.Message, null, null, null);
    }

    // =========================================================================
    // US10 (Tiendat264): Check-in ghi nhận xe vãng lai & cấp vé QR tại cổng
    // =========================================================================
    public (bool Ok, string Message, ParkingSession? Session) WalkInCheckIn(
        string licensePlate,
        string vehicleType,
        string? preferredSlotCode,
        string? customerName,
        string? actorName = null)
    {
        lock (_lock)
        {
            AutoExpireOverdueBookingsLocked();
            var actor = string.IsNullOrWhiteSpace(actorName) ? "Đoàn Tiến Đạt" : actorName.Trim();
            var cleanPlate = (licensePlate ?? "").Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(cleanPlate) || cleanPlate.Length < 5)
                return (false, "Vui lòng nhập biển số xe vãng lai hợp lệ (VD: 59X3-888.12).", null);

            if (_sessions.Any(s => s.Status == "ACTIVE" && s.LicensePlate.Equals(cleanPlate, StringComparison.OrdinalIgnoreCase)))
                return (false, $"Xe biển số {cleanPlate} hiện đang có phiên đỗ ACTIVE trong bãi.", null);

            var cleanVt = (vehicleType ?? "GAS_CAR").Trim().ToUpperInvariant();
            bool isEv = cleanVt is "EV_CAR" or "EV_BIKE";
            bool isBike = cleanVt is "GAS_BIKE" or "EV_BIKE" or "MOTORBIKE";
            string dbType = isBike ? "MOTORBIKE" : "CAR";

            ParkingSlot? slot = null;
            if (!string.IsNullOrWhiteSpace(preferredSlotCode))
            {
                var pref = preferredSlotCode.Trim().ToUpperInvariant();
                slot = _slots.FirstOrDefault(s => s.SlotCode.Equals(pref, StringComparison.OrdinalIgnoreCase));
                if (slot is null) return (false, $"Không tìm thấy vị trí ô {pref}.", null);
                var prefZone = _zones.FirstOrDefault(z => z.Id == slot.ZoneId);
                if (prefZone is not null && !prefZone.IsActive)
                    return (false, $"Phân khu {prefZone.ZoneCode} hiện đang tạm ngưng tiếp nhận xe.", null);
                if (slot.Status != "AVAILABLE") return (false, $"Ô {pref} hiện không trống ({slot.Status}).", null);
                if (_pricing.PcccBasementEvLock && slot.ZoneId == 3 && isEv)
                    return (false, "Khóa PCCC: Không được gán xe điện vãng lai xuống Tầng hầm B1 (Zone TH).", null);
                var requiredVt = GetRequiredVehicleTypeForSlot(slot.SlotCode);
                if (cleanVt != requiredVt)
                    return (false, $"Ô {pref} chỉ dành riêng cho {GetVehicleTypeLabel(requiredVt)}, không tương thích với {GetVehicleTypeLabel(cleanVt)}.", null);
            }
            else
            {
                // Tự động tìm ô trống phù hợp (xe điện ưu tiên Zone EV, xe xăng tránh Zone EV trước)
                slot = _slots.FirstOrDefault(s =>
                    s.Status == "AVAILABLE" &&
                    s.VehicleType == dbType &&
                    (_zones.FirstOrDefault(z => z.Id == s.ZoneId)?.IsActive ?? true) &&
                    (isEv ? s.ZoneId == 1 : s.ZoneId is 2 or 3));

                slot ??= _slots.FirstOrDefault(s =>
                    s.Status == "AVAILABLE" &&
                    s.VehicleType == dbType &&
                    (_zones.FirstOrDefault(z => z.Id == s.ZoneId)?.IsActive ?? true) &&
                    !(_pricing.PcccBasementEvLock && s.ZoneId == 3 && isEv) &&
                    (isEv || s.ZoneId != 1));
            }

            if (slot is null)
                return (false, "Hiện tại không còn ô trống phù hợp cho loại xe này.", null);

            var qrToken = $"QR-WL-{DateTime.Now:yyMMdd}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";

            slot.Status = "OCCUPIED";
            slot.CurrentPlate = cleanPlate;
            slot.UpdatedAt = DateTimeOffset.UtcNow;

            var session = new ParkingSession
            {
                Id = ++_nextSessionId,
                QrToken = qrToken,
                CardUid = null,
                IsMonthlyPass = false,
                BookingId = null,
                SlotId = slot.Id,
                SlotCode = slot.SlotCode,
                LicensePlate = cleanPlate,
                VehicleType = dbType,
                CustomerName = string.IsNullOrWhiteSpace(customerName) ? "Khách vãng lai" : customerName.Trim(),
                CheckInTime = DateTimeOffset.UtcNow,
                Status = "ACTIVE",
                PaymentMethod = "PENDING",
                Notes = $"Xe vãng lai vào cổng ({cleanVt}) — Cấp vé QR {qrToken}"
            };

            _sessions.Insert(0, session);
            RecordAudit(actor, "GATE_STAFF", "GATE", "Tiếp nhận xe vãng lai", slot.SlotCode, $"Xe {cleanPlate} ({cleanVt}) • Vé QR {qrToken}");
            return (true, $"Đã tiếp nhận xe vãng lai {cleanPlate} vào ô {slot.SlotCode}. Mã vé QR: {qrToken}.", session);
        }
    }

    // =========================================================================
    // US11 (PSang275): Check-out & tính phí tự động (đọc động từ PricingConfig)
    // =========================================================================
    public (bool Ok, string Message, FeeBreakdown? Breakdown) CalculateCheckoutFee(
        string queryCodeOrPlate,
        double? customDurationHours,
        double? customOvertimeHours,
        double? evKwh,
        int? idleMinutes)
    {
        lock (_lock)
        {
            var q = (queryCodeOrPlate ?? "").Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(q))
                return (false, "Vui lòng quét mã QR bằng Camera hoặc nhập Mã vé / Biển số / Mã ô đỗ.", null);

            var session = _sessions.FirstOrDefault(s =>
                s.Status == "ACTIVE" &&
                (s.QrToken.Equals(q, StringComparison.OrdinalIgnoreCase) ||
                 (!string.IsNullOrWhiteSpace(s.CardUid) && s.CardUid.Equals(q, StringComparison.OrdinalIgnoreCase)) ||
                 s.LicensePlate.Equals(q, StringComparison.OrdinalIgnoreCase) ||
                 s.SlotCode.Equals(q, StringComparison.OrdinalIgnoreCase)));

            if (session is null)
            {
                var completed = _sessions.FirstOrDefault(s =>
                    s.Status == "COMPLETED" &&
                    (s.QrToken.Equals(q, StringComparison.OrdinalIgnoreCase) ||
                     (!string.IsNullOrWhiteSpace(s.CardUid) && s.CardUid.Equals(q, StringComparison.OrdinalIgnoreCase))));
                if (completed is not null)
                    return (false, $"Vé QR {completed.QrToken} ({completed.LicensePlate}) đã hoàn tất thanh toán Check-out trước đó ({completed.FeeAmount:N0}đ), không thể thu phí lặp lại.", null);

                var pendingBk = _bookings.FirstOrDefault(b =>
                    b.Status == "RESERVED" &&
                    (b.BookingCode.Equals(q, StringComparison.OrdinalIgnoreCase) ||
                     b.LicensePlate.Equals(q, StringComparison.OrdinalIgnoreCase)));
                if (pendingBk is not null)
                    return (false, $"Mã {pendingBk.BookingCode} ({pendingBk.LicensePlate}) là lịch đặt trước chưa Check-in vào bãi. Vui lòng quét ở tab Check-in Đặt trước / Vé tháng.", null);

                return (false, $"Không tìm thấy phiên xe đang đỗ (ACTIVE) khớp với mã \"{q}\".", null);
            }

            var booking = session.BookingId is not null
                ? _bookings.FirstOrDefault(b => b.Id == session.BookingId.Value)
                : _bookings.FirstOrDefault(b =>
                    b.Status == "CHECKED_IN" &&
                    b.SlotCode.Equals(session.SlotCode, StringComparison.OrdinalIgnoreCase) &&
                    b.LicensePlate.Equals(session.LicensePlate, StringComparison.OrdinalIgnoreCase));

            var slot = _slots.FirstOrDefault(s => s.SlotCode.Equals(session.SlotCode, StringComparison.OrdinalIgnoreCase));
            var resolvedSlotCode = slot?.SlotCode ?? session.SlotCode;
            var zoneId = slot?.ZoneId ?? (resolvedSlotCode.StartsWith("EV-") ? 1 : resolvedSlotCode.StartsWith("NT-") ? 2 : resolvedSlotCode.StartsWith("TH-") ? 3 : 4);
            var zone = _zones.FirstOrDefault(z => z.Id == zoneId) ?? _zones[0];

            var plate = session?.LicensePlate ?? booking?.LicensePlate ?? slot?.CurrentPlate ?? "51K-888.99";
            var customerName = session?.CustomerName ?? booking?.CustomerName ?? "Khách gửi xe SmartPark";
            var vehicleType = session?.VehicleType ?? booking?.VehicleType ?? slot?.VehicleType ?? "CAR";
            bool isMotorbike = vehicleType == "MOTORBIKE" || resolvedSlotCode.Contains("-X");

            var now = DateTimeOffset.UtcNow;
            var checkIn = session?.CheckInTime ?? booking?.StartTime ?? now.AddHours(-2.0);
            var linkedBooking = session?.BookingId is not null
                ? _bookings.FirstOrDefault(b => b.Id == session.BookingId.Value && b.SlotCode.Equals(resolvedSlotCode, StringComparison.OrdinalIgnoreCase))
                : booking;
            var hasBooking = linkedBooking is not null;
            var expectedEnd = linkedBooking?.EndTime ?? checkIn.AddHours(2);

            // Tự động tính thời lượng thực tế từ CheckInTime đến hiện tại (không cho nhân viên cổng nhập tay)
            int rawMinutes = Math.Max(30, (int)Math.Round((now - checkIn).TotalMinutes));

            int halfHourBlocks = (rawMinutes + 29) / 30;
            double billedHours = Math.Max(1.0, halfHourBlocks * 0.5);

            int hourlyRate = isMotorbike ? _pricing.MotorbikeBlockRate : zone.HourlyRate;

            // Kiểm tra xe Vé tháng cố định -> Miễn phí đỗ xe & không phạt quá giờ (chỉ tính điện sạc EV nếu có)
            var matchedPass = _monthlyPasses.FirstOrDefault(m =>
                m.Status == "ACTIVE" &&
                (m.SlotCode.Equals(resolvedSlotCode, StringComparison.OrdinalIgnoreCase) &&
                 m.LicensePlate.Equals(plate, StringComparison.OrdinalIgnoreCase)));
            bool isMonthlyPass = (session?.IsMonthlyPass ?? false) || matchedPass is not null;

            int baseFee = isMonthlyPass
                ? 0
                : (isMotorbike
                    ? Math.Max(1, (int)Math.Ceiling(billedHours / 4.0)) * _pricing.MotorbikeBlockRate
                    : (int)Math.Round(billedHours * hourlyRate));

            // Tự động tính phút quá giờ (chỉ áp dụng nếu xe có lịch đặt trước theo lượt và vượt quá 15 phút ân hạn)
            int overtimeMinutes = 0;
            double overtimeHours = 0;
            if (!isMonthlyPass && hasBooking && now > expectedEnd.AddMinutes(_pricing.OvertimeGraceMinutes))
            {
                overtimeMinutes = (int)Math.Round((now - expectedEnd).TotalMinutes);
            }

            int overtimeSurcharge = 0;
            if (!isMonthlyPass && overtimeMinutes > _pricing.OvertimeGraceMinutes)
            {
                int otHalfBlocks = (overtimeMinutes + 29) / 30;
                overtimeHours = otHalfBlocks * 0.5;
                overtimeSurcharge = (int)Math.Round(overtimeHours * hourlyRate * _pricing.OvertimeMultiplier);
            }

            // Tự động đọc điện năng sạc & thời gian chiếm trụ từ hệ thống trụ sạc Zone EV (khu xăng luôn = 0)
            bool isEvZone = zone.ZoneCode == "ZONE-EV" || resolvedSlotCode.StartsWith("EV-");
            double actualKwh = 0;
            int rawIdleMins = 0;
            if (isEvZone)
            {
                var charger = _chargers.FirstOrDefault(c => c.SlotCode.Equals(resolvedSlotCode, StringComparison.OrdinalIgnoreCase));
                double kwSpeed = isMotorbike ? 1.2 : ((charger?.PowerKw ?? 22) >= 60 ? 11.0 : 7.4);
                double chargeHours = Math.Min(billedHours, isMotorbike ? 2.0 : 2.5);
                actualKwh = Math.Round(chargeHours * kwSpeed, 1);
                if (rawMinutes > 140)
                {
                    rawIdleMins = Math.Min(45, (rawMinutes - 140));
                }
            }

            int evRatePerKwh = _pricing.EvKwhRate;
            int evChargingFee = (int)Math.Round(actualKwh * evRatePerKwh);

            int chargeableIdleMins = rawIdleMins > _pricing.ChargerIdleGraceMinutes
                ? (rawIdleMins - _pricing.ChargerIdleGraceMinutes)
                : 0;
            int idleFee = chargeableIdleMins * _pricing.ChargerIdleFeePerMin;

            int totalFee = baseFee + overtimeSurcharge + evChargingFee + idleFee;

            var summaryParts = new List<string>
            {
                isMonthlyPass
                    ? $"Vé tháng cố định {matchedPass?.PassCode ?? session?.QrToken} (Miễn phí gửi xe: 0đ)"
                    : (isMotorbike
                        ? $"Phí đỗ xe máy ({billedHours:0.#}h): {baseFee:N0}đ"
                        : $"Phí đỗ theo giờ ({billedHours:0.#}h × {hourlyRate:N0}đ): {baseFee:N0}đ")
            };
            if (overtimeSurcharge > 0)
                summaryParts.Add($"Phụ phí quá giờ {_pricing.OvertimeMultiplier}x ({overtimeHours:0.#}h): +{overtimeSurcharge:N0}đ");
            if (evChargingFee > 0)
                summaryParts.Add($"Điện sạc EV ({actualKwh:0.#} kWh × {evRatePerKwh:N0}đ): +{evChargingFee:N0}đ");
            if (idleFee > 0)
                summaryParts.Add($"Phí chiếm trụ ({chargeableIdleMins}p × {_pricing.ChargerIdleFeePerMin:N0}đ): +{idleFee:N0}đ");

            var breakdown = new FeeBreakdown
            {
                QrToken = session?.QrToken ?? booking?.BookingCode ?? $"QR-IN-{resolvedSlotCode}",
                CardUid = session?.CardUid ?? matchedPass?.CardUid ?? booking?.CardUid,
                IsMonthlyPass = isMonthlyPass,
                HasBooking = !isMonthlyPass && hasBooking,
                LicensePlate = plate,
                CustomerName = customerName,
                VehicleType = isMotorbike ? "MOTORBIKE" : "CAR",
                SlotCode = resolvedSlotCode,
                ZoneCode = zone.ZoneCode,
                ZoneName = zone.ZoneName,
                CheckInTime = checkIn,
                ExpectedEndTime = (!isMonthlyPass && hasBooking) ? expectedEnd : null,
                CheckOutTime = now,
                RawMinutes = rawMinutes,
                BilledHours = billedHours,
                HourlyRate = hourlyRate,
                BaseFee = baseFee,
                OvertimeMinutes = overtimeMinutes,
                OvertimeHours = overtimeHours,
                OvertimeSurcharge = overtimeSurcharge,
                EvKwh = actualKwh,
                EvRatePerKwh = evRatePerKwh,
                EvChargingFee = evChargingFee,
                IdleMinutes = chargeableIdleMins,
                IdleFee = idleFee,
                TotalFee = totalFee,
                FormulaSummary = string.Join(" • ", summaryParts)
            };

            return (true, $"Đã tính phí tự động cho xe {plate} tại ô {resolvedSlotCode}.", breakdown);
        }
    }

    // =========================================================================
    // US12 (Tiendat264): Xác nhận thanh toán thu phí tại cổng & tự động giải phóng ô đỗ
    // =========================================================================
    public (bool Ok, string Message, ParkingSession? Session) ConfirmCheckoutPayment(
        string queryCodeOrPlate,
        string paymentMethod,
        double? customDurationHours,
        double? customOvertimeHours,
        double? evKwh,
        int? idleMinutes,
        string? actorName = null)
    {
        var calc = CalculateCheckoutFee(queryCodeOrPlate, customDurationHours, customOvertimeHours, evKwh, idleMinutes);
        if (!calc.Ok || calc.Breakdown is null)
            return (false, calc.Message, null);

        lock (_lock)
        {
            var actor = string.IsNullOrWhiteSpace(actorName) ? "Đoàn Tiến Đạt" : actorName.Trim();
            var b = calc.Breakdown;
            var session = _sessions.FirstOrDefault(s =>
                s.Status == "ACTIVE" &&
                (s.QrToken.Equals(b.QrToken, StringComparison.OrdinalIgnoreCase) ||
                 s.SlotCode.Equals(b.SlotCode, StringComparison.OrdinalIgnoreCase)));

            if (session is null)
            {
                return (false, $"Phiên đỗ xe của {b.LicensePlate} (Mã {b.QrToken}) không còn ở trạng thái đang đỗ hoặc đã được thanh toán Check-out trước đó.", null);
            }

            session.CheckOutTime = DateTimeOffset.UtcNow;
            session.DurationHours = (decimal)b.BilledHours;
            session.BaseFee = b.BaseFee;
            session.OvertimeFee = b.OvertimeSurcharge;
            session.EvChargingFee = b.EvChargingFee;
            session.IdleFee = b.IdleFee;
            session.FeeAmount = b.TotalFee;
            session.PaymentMethod = b.IsMonthlyPass && b.TotalFee == 0
                ? "MONTHLY_PASS"
                : (string.IsNullOrWhiteSpace(paymentMethod) ? "QR_TRANSFER" : paymentMethod.Trim().ToUpperInvariant());
            session.Status = "COMPLETED";
            session.Notes = b.FormulaSummary;

            // Hoàn tất booking liên quan (nếu có)
            var bk = session.BookingId is not null
                ? _bookings.FirstOrDefault(x => x.Id == session.BookingId.Value && x.Status is "RESERVED" or "CHECKED_IN")
                : _bookings.FirstOrDefault(x =>
                    x.Status is "RESERVED" or "CHECKED_IN" &&
                    (x.BookingCode.Equals(b.QrToken, StringComparison.OrdinalIgnoreCase) ||
                     (x.SlotCode.Equals(b.SlotCode, StringComparison.OrdinalIgnoreCase) && x.LicensePlate.Equals(b.LicensePlate, StringComparison.OrdinalIgnoreCase))));
            if (bk is not null) bk.Status = "COMPLETED";

            // Giải phóng ô đỗ về AVAILABLE (nếu là ô Vé tháng cố định -> trả về RESERVED giữ riêng cho chủ vé)
            var slot = _slots.FirstOrDefault(s => s.SlotCode.Equals(b.SlotCode, StringComparison.OrdinalIgnoreCase));
            var activePass = _monthlyPasses.FirstOrDefault(m => m.Status == "ACTIVE" && m.SlotCode.Equals(b.SlotCode, StringComparison.OrdinalIgnoreCase));
            if (slot is not null)
            {
                if (activePass is not null)
                {
                    slot.Status = "RESERVED";
                    slot.CurrentPlate = activePass.LicensePlate;
                }
                else
                {
                    slot.Status = "AVAILABLE";
                    slot.CurrentPlate = null;
                }
                slot.UpdatedAt = DateTimeOffset.UtcNow;
            }

            // Đồng bộ trụ sạc EV tương ứng về ONLINE nếu đang CHARGING
            var charger = _chargers.FirstOrDefault(c => c.SlotCode.Equals(b.SlotCode, StringComparison.OrdinalIgnoreCase));
            if (charger is not null && charger.Status == "CHARGING")
            {
                charger.Status = "ONLINE";
                charger.CurrentPlate = null;
                charger.Notes = "Hoạt động ổn định — Sẵn sàng đón xe điện";
                charger.LastChecked = DateTimeOffset.UtcNow;
            }

            string cardNote = b.IsMonthlyPass
                ? $"Vé tháng cố định (giữ nguyên ô {b.SlotCode})"
                : $"Giải phóng ô {b.SlotCode} & vô hiệu hóa vé QR";

            RecordAudit(actor, "GATE_STAFF", "GATE", "Check-out & Thu phí", b.SlotCode, $"Thu {b.TotalFee:N0}đ ({session.PaymentMethod}) • Xe {b.LicensePlate} • {cardNote}");
            return (true, $"Đã xác nhận Check-out ({b.TotalFee:N0}đ • {session.PaymentMethod}) cho xe {b.LicensePlate}. {cardNote}.", session);
        }
    }

    // =========================================================================
    // US28 (PSang275): Đăng ký & gia hạn gói vé tháng cố định chỗ
    // =========================================================================
    public static (int BasePrice, int DiscountPercent, int TotalAmount) ComputeMonthlyPassPricing(string zoneCode, string vehicleType, int months)
    {
        bool isBike = vehicleType is "MOTORBIKE" or "GAS_BIKE" or "EV_BIKE";
        bool isEv = vehicleType is "EV_CAR" or "EV_BIKE" || zoneCode == "ZONE-EV";

        int baseMonthly = isBike
            ? (isEv ? 300000 : 250000)
            : zoneCode switch
            {
                "ZONE-VIP" => 2200000,
                "ZONE-EV" => 1600000,
                "ZONE-TH" => 1500000,
                _ => 1200000
            };

        int discount = months switch { 12 => 15, 6 => 10, 3 => 5, _ => 0 };
        int total = (int)Math.Round(baseMonthly * months * ((100 - discount) / 100.0));
        return (baseMonthly, discount, total);
    }

    public (bool Ok, string Message, MonthlyPass? Pass) RegisterMonthlyPass(
        string customerName, string customerPhone, string licensePlate, string vehicleType, string slotCode, int months, string? voucherCode = null)
    {
        lock (_lock)
        {
            AutoExpireOverdueBookingsLocked();
            var cleanSlot = (slotCode ?? "").Trim().ToUpperInvariant();
            var cleanPlate = (licensePlate ?? "").Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(cleanPlate) || cleanPlate.Length < 5)
                return (false, "Vui lòng nhập biển số xe hợp lệ để đăng ký gói vé tháng.", null);

            if (months is not (1 or 3 or 6 or 12)) months = 1;

            var slot = _slots.FirstOrDefault(s => s.SlotCode.Equals(cleanSlot, StringComparison.OrdinalIgnoreCase));
            if (slot is null) return (false, $"Không tìm thấy mã ô đỗ {cleanSlot}.", null);

            var zoneCheck = _zones.FirstOrDefault(z => z.Id == slot.ZoneId);
            if (zoneCheck is not null && !zoneCheck.IsActive)
                return (false, $"Phân khu {zoneCheck.ZoneCode} hiện đang tạm ngưng tiếp nhận đăng ký gói vé tháng.", null);

            bool isEv = vehicleType is "EV_CAR" or "EV_BIKE";
            if (slot.ZoneId == 3 && isEv)
                return (false, "Khóa an toàn PCCC: Tầng hầm B1 (Zone TH) không nhận đăng ký vé tháng cho xe điện.", null);

            var requiredVt = GetRequiredVehicleTypeForSlot(slot.SlotCode);
            var cleanVt = (vehicleType ?? "").Trim().ToUpperInvariant();
            if (!string.IsNullOrWhiteSpace(cleanVt) && cleanVt != requiredVt)
                return (false, $"Ô cố định {slot.SlotCode} chỉ dành cho {GetVehicleTypeLabel(requiredVt)}, không tương thích với {GetVehicleTypeLabel(cleanVt)}.", null);

            if (_monthlyPasses.Any(m => m.Status == "ACTIVE" && m.SlotCode.Equals(cleanSlot, StringComparison.OrdinalIgnoreCase)) || slot.Status != "AVAILABLE")
                return (false, $"Khóa trùng ô: Vị trí {cleanSlot} đã có xe cố định hoặc không còn trống.", null);

            var existingPassOnPlate = _monthlyPasses.FirstOrDefault(m => m.Status == "ACTIVE" && m.LicensePlate.Equals(cleanPlate, StringComparison.OrdinalIgnoreCase));
            if (existingPassOnPlate is not null)
                return (false, $"Biển số {cleanPlate} đang có gói vé tháng hiệu lực ({existingPassOnPlate.PassCode}) tại ô {existingPassOnPlate.SlotCode}.", null);

            var zone = _zones.FirstOrDefault(z => z.Id == slot.ZoneId) ?? _zones[1];
            var resolvedVt = string.IsNullOrWhiteSpace(cleanVt) ? requiredVt : cleanVt;
            var (baseMonthly, discount, total) = ComputeMonthlyPassPricing(zone.ZoneCode, resolvedVt, months);

            int extraVoucherDiscount = 0;
            string appliedVoucherNote = "";
            if (!string.IsNullOrWhiteSpace(voucherCode))
            {
                var vCode = voucherCode.Trim().ToUpperInvariant();
                var v = _vouchers.FirstOrDefault(x => x.Code.Equals(vCode, StringComparison.OrdinalIgnoreCase));
                if (v is null)
                    return (false, $"Mã ưu đãi \"{vCode}\" không tồn tại trên hệ thống.", null);
                if (!v.IsActive)
                    return (false, $"Mã ưu đãi \"{vCode}\" hiện đã tạm ngưng áp dụng.", null);
                if (v.ExpiryDate < DateTimeOffset.UtcNow)
                    return (false, $"Mã ưu đãi \"{vCode}\" đã hết hạn sử dụng.", null);
                if (v.ApplicableTarget == "EV" && zone.ZoneCode != "ZONE-EV")
                    return (false, $"Mã ưu đãi \"{vCode}\" chỉ áp dụng cho Khu Xe Điện (Zone EV), không dùng được cho {zone.ZoneCode}.", null);

                extraVoucherDiscount = v.DiscountPercent;
                total = (int)Math.Round(total * ((100 - extraVoucherDiscount) / 100.0));
                v.UsageCount++;
                appliedVoucherNote = $" + Voucher {v.Code} (-{v.DiscountPercent}%)";
            }

            var passCode = $"QR-MP-{DateTime.Now:yyMMdd}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";
            var now = DateTimeOffset.UtcNow;

            var pass = new MonthlyPass
            {
                Id = ++_nextPassId,
                PassCode = passCode,
                CustomerName = string.IsNullOrWhiteSpace(customerName) ? "Phạm Minh Khách" : customerName.Trim(),
                CustomerPhone = string.IsNullOrWhiteSpace(customerPhone) ? "0906789012" : customerPhone.Trim(),
                LicensePlate = cleanPlate,
                VehicleType = resolvedVt,
                ZoneCode = zone.ZoneCode,
                SlotCode = slot.SlotCode,
                Months = months,
                DiscountPercent = Math.Min(50, discount + extraVoucherDiscount),
                MonthlyBasePrice = baseMonthly,
                TotalAmount = total,
                StartDate = now,
                EndDate = now.AddMonths(months),
                Status = "ACTIVE",
                CreatedAt = now
            };

            slot.Status = "RESERVED";
            slot.CurrentPlate = cleanPlate;
            slot.UpdatedAt = now;

            _monthlyPasses.Insert(0, pass);
            RecordAudit(pass.CustomerName, "CUSTOMER", "BOOKING", "Đăng ký gói vé tháng", slot.SlotCode, $"Mã {passCode} • {months} tháng • {total:N0}đ{appliedVoucherNote}");
            return (true, $"Đăng ký thành công gói vé tháng {months} tháng tại ô cố định {slot.SlotCode} (Ưu đãi -{discount}%{appliedVoucherNote}).", pass);
        }
    }

    public (bool Ok, string Message, MonthlyPass? Pass) RenewMonthlyPass(long passId, int addMonths, string? voucherCode = null)
    {
        lock (_lock)
        {
            var pass = _monthlyPasses.FirstOrDefault(m => m.Id == passId);
            if (pass is null) return (false, "Không tìm thấy gói vé tháng cần gia hạn.", null);
            if (addMonths is not (1 or 3 or 6 or 12)) addMonths = 3;

            var (baseMonthly, discount, addedAmount) = ComputeMonthlyPassPricing(pass.ZoneCode, pass.VehicleType, addMonths);
            int extraVoucherDiscount = 0;
            string appliedVoucherNote = "";
            if (!string.IsNullOrWhiteSpace(voucherCode))
            {
                var vCode = voucherCode.Trim().ToUpperInvariant();
                var v = _vouchers.FirstOrDefault(x => x.Code.Equals(vCode, StringComparison.OrdinalIgnoreCase));
                if (v is null)
                    return (false, $"Mã ưu đãi \"{vCode}\" không tồn tại trên hệ thống.", null);
                if (!v.IsActive)
                    return (false, $"Mã ưu đãi \"{vCode}\" hiện đã tạm ngưng áp dụng.", null);
                if (v.ExpiryDate < DateTimeOffset.UtcNow)
                    return (false, $"Mã ưu đãi \"{vCode}\" đã hết hạn sử dụng.", null);
                if (v.ApplicableTarget == "EV" && pass.ZoneCode != "ZONE-EV")
                    return (false, $"Mã ưu đãi \"{vCode}\" chỉ áp dụng cho Khu Xe Điện (Zone EV), không dùng được cho {pass.ZoneCode}.", null);

                extraVoucherDiscount = v.DiscountPercent;
                addedAmount = (int)Math.Round(addedAmount * ((100 - extraVoucherDiscount) / 100.0));
                v.UsageCount++;
                appliedVoucherNote = $" + Voucher {v.Code} (-{v.DiscountPercent}%)";
            }

            pass.Months += addMonths;
            pass.DiscountPercent = Math.Max(pass.DiscountPercent, Math.Min(50, discount + extraVoucherDiscount));
            pass.MonthlyBasePrice = baseMonthly;
            pass.TotalAmount += addedAmount;
            pass.EndDate = (pass.EndDate > DateTimeOffset.UtcNow ? pass.EndDate : DateTimeOffset.UtcNow).AddMonths(addMonths);
            pass.Status = "ACTIVE";

            RecordAudit(pass.CustomerName, "CUSTOMER", "BOOKING", "Gia hạn gói vé tháng", pass.SlotCode, $"Mã {pass.PassCode} • +{addMonths} tháng • +{addedAmount:N0}đ (-{discount}%{appliedVoucherNote})");
            return (true, $"Đã gia hạn gói vé tháng {pass.PassCode} (Ô {pass.SlotCode}) thêm {addMonths} tháng (-{discount}%{appliedVoucherNote}).", pass);
        }
    }

    // =========================================================================
    // US14 (vovietthang11-ops): Bảo trì 12 trụ sạc VinFast EV, khóa/mở ô hư hỏng & PCCC B1
    // =========================================================================
    public (bool Ok, string Message, EvCharger? Charger) UpdateEvCharger(long id, string status, string? notes, string? actorName = null, string? proofImage = null)
    {
        lock (_lock)
        {
            var actor = string.IsNullOrWhiteSpace(actorName) ? "Trần Kỹ Thuật" : actorName.Trim();
            var ch = _chargers.FirstOrDefault(c => c.Id == id);
            if (ch is null) return (false, "Không tìm thấy trụ sạc EV.", null);

            var prevStatus = ch.Status;
            var st = (status ?? "ONLINE").Trim().ToUpperInvariant();
            if (st is not ("ONLINE" or "CHARGING" or "MAINTENANCE")) st = "ONLINE";

            var slot = _slots.FirstOrDefault(s => s.SlotCode.Equals(ch.SlotCode, StringComparison.OrdinalIgnoreCase));
            if (st == "MAINTENANCE" && slot is not null)
            {
                if (slot.Status == "OCCUPIED")
                    return (false, $"Không thể chuyển trụ {ch.ChargerCode} sang bảo trì vì ô {slot.SlotCode} đang có xe ({slot.CurrentPlate}) đỗ/sạc.", ch);
                if (slot.Status == "RESERVED")
                    return (false, $"Không thể chuyển trụ {ch.ChargerCode} sang bảo trì vì ô {slot.SlotCode} đang có lịch đặt trước hoặc khóa cố định Vé tháng ({slot.CurrentPlate}). Vui lòng điều chuyển trước.", ch);
            }

            if (prevStatus == "MAINTENANCE" && st != "MAINTENANCE" && string.IsNullOrWhiteSpace(proofImage))
            {
                return (false, $"Vui lòng đính kèm ảnh chụp nghiệm thu sau khi sửa chữa trụ {ch.ChargerCode} trước khi mở lại hoạt động.", ch);
            }

            ch.Status = st;

            var trimmedNote = (notes ?? "").Trim();
            bool isStaleChargingNote = trimmedNote.Contains("cấp nguồn sạc", StringComparison.OrdinalIgnoreCase);
            bool isStaleMaintNote = trimmedNote.Contains("bảo trì", StringComparison.OrdinalIgnoreCase) || trimmedNote.Contains("tạm ngưng", StringComparison.OrdinalIgnoreCase);

            if (st == "MAINTENANCE")
            {
                ch.CurrentPlate = null;
                ch.Notes = (string.IsNullOrWhiteSpace(trimmedNote) || isStaleChargingNote)
                    ? "Đang bảo trì kỹ thuật — Tạm ngưng cấp nguồn sạc"
                    : trimmedNote;
            }
            else if (st == "ONLINE")
            {
                ch.CurrentPlate = null;
                ch.Notes = (string.IsNullOrWhiteSpace(trimmedNote) || isStaleMaintNote || isStaleChargingNote)
                    ? "Hoạt động ổn định — Sẵn sàng đón xe điện"
                    : trimmedNote;
            }
            else // CHARGING
            {
                ch.Notes = (string.IsNullOrWhiteSpace(trimmedNote) || isStaleMaintNote)
                    ? "Đang cấp nguồn sạc ổn định"
                    : trimmedNote;
            }
            ch.LastChecked = DateTimeOffset.UtcNow;

            if (slot is not null)
            {
                if (st == "MAINTENANCE")
                {
                    slot.Status = "MAINTENANCE";
                    slot.CurrentPlate = null;
                }
                else if (slot.Status == "MAINTENANCE")
                {
                    var activePass = _monthlyPasses.FirstOrDefault(m => m.Status == "ACTIVE" && m.SlotCode.Equals(slot.SlotCode, StringComparison.OrdinalIgnoreCase));
                    if (activePass is not null)
                    {
                        slot.Status = "RESERVED";
                        slot.CurrentPlate = activePass.LicensePlate;
                    }
                    else
                    {
                        slot.Status = "AVAILABLE";
                        slot.CurrentPlate = null;
                    }
                }
                slot.UpdatedAt = DateTimeOffset.UtcNow;
            }

            if (prevStatus == "MAINTENANCE" && st != "MAINTENANCE" && !string.IsNullOrWhiteSpace(proofImage))
            {
                _maintenanceProofs.Insert(0, new MaintenanceProof
                {
                    Id = ++_nextMaintenanceProofId,
                    TargetType = "CHARGER",
                    TargetCode = $"{ch.ChargerCode} ({ch.SlotCode})",
                    ActionLabel = "Mở lại trụ sạc EV sau bảo trì",
                    TechnicianName = actor,
                    ResolutionNote = string.IsNullOrWhiteSpace(trimmedNote) ? "Đã kiểm tra an toàn điện, tiếp địa & mở lại trụ sạc." : trimmedNote,
                    ProofImage = proofImage,
                    Status = "PENDING_REVIEW",
                    CreatedAt = DateTimeOffset.UtcNow
                });
            }

            RecordAudit(actor, "TECHNICIAN", "MAINTENANCE", "Cập nhật trụ sạc EV", ch.ChargerCode, $"Ô {ch.SlotCode} → {ch.Status} ({ch.Notes})");
            return (true, prevStatus == "MAINTENANCE" && st != "MAINTENANCE"
                ? $"Đã nghiệm thu (kèm ảnh) và mở lại trụ sạc {ch.ChargerCode} ({ch.SlotCode}) — đã gửi biên bản cho Quản lý ca."
                : $"Đã cập nhật trụ sạc {ch.ChargerCode} ({ch.SlotCode}) sang trạng thái {ch.Status}.", ch);
        }
    }

    public (bool Ok, string Message, ParkingSlot? Slot) ToggleSlotMaintenance(string slotCode, bool lockForMaintenance, string? actorName = null, string? proofImage = null, string? resolutionNote = null)
    {
        lock (_lock)
        {
            var actor = string.IsNullOrWhiteSpace(actorName) ? "Trần Kỹ Thuật" : actorName.Trim();
            var clean = (slotCode ?? "").Trim().ToUpperInvariant();
            var slot = _slots.FirstOrDefault(s => s.SlotCode.Equals(clean, StringComparison.OrdinalIgnoreCase));
            if (slot is null) return (false, $"Không tìm thấy vị trí ô {clean}.", null);

            if (lockForMaintenance)
            {
                if (slot.Status == "OCCUPIED")
                    return (false, $"Ô {slot.SlotCode} đang có xe đỗ ({slot.CurrentPlate}), không thể khóa bảo trì ngay.", slot);
                if (slot.Status == "RESERVED")
                    return (false, $"Ô {slot.SlotCode} đang có lịch đặt trước hoặc khóa cố định vé tháng ({slot.CurrentPlate}). Vui lòng hủy/điều chuyển chỗ trước khi khóa bảo trì.", slot);
                slot.Status = "MAINTENANCE";
                slot.CurrentPlate = null;
            }
            else
            {
                if (slot.Status == "MAINTENANCE" && string.IsNullOrWhiteSpace(proofImage))
                    return (false, $"Vui lòng đính kèm ảnh chụp nghiệm thu khắc phục cho ô {slot.SlotCode} trước khi mở lại sẵn sàng.", slot);

                var activePass = _monthlyPasses.FirstOrDefault(m => m.Status == "ACTIVE" && m.SlotCode.Equals(slot.SlotCode, StringComparison.OrdinalIgnoreCase));
                if (activePass is not null)
                {
                    slot.Status = "RESERVED";
                    slot.CurrentPlate = activePass.LicensePlate;
                }
                else
                {
                    slot.Status = "AVAILABLE";
                    slot.CurrentPlate = null;
                }

                // Đồng bộ mở lại trụ sạc EV nếu ô này gắn trụ sạc đang MAINTENANCE
                var ch = _chargers.FirstOrDefault(c => c.SlotCode.Equals(slot.SlotCode, StringComparison.OrdinalIgnoreCase) && c.Status == "MAINTENANCE");
                if (ch is not null)
                {
                    ch.Status = "ONLINE";
                    ch.CurrentPlate = null;
                    ch.Notes = string.IsNullOrWhiteSpace(resolutionNote) ? "Hoạt động ổn định — Đã nghiệm thu mở lại" : resolutionNote.Trim();
                    ch.LastChecked = DateTimeOffset.UtcNow;
                }

                if (!string.IsNullOrWhiteSpace(proofImage))
                {
                    _maintenanceProofs.Insert(0, new MaintenanceProof
                    {
                        Id = ++_nextMaintenanceProofId,
                        TargetType = "SLOT",
                        TargetCode = slot.SlotCode,
                        ActionLabel = "Nghiệm thu & mở lại ô bảo trì",
                        TechnicianName = actor,
                        ResolutionNote = string.IsNullOrWhiteSpace(resolutionNote) ? $"Đã hoàn tất khắc phục mặt bằng & thiết bị ô {slot.SlotCode}." : resolutionNote.Trim(),
                        ProofImage = proofImage,
                        Status = "PENDING_REVIEW",
                        CreatedAt = DateTimeOffset.UtcNow
                    });
                }
            }
            slot.UpdatedAt = DateTimeOffset.UtcNow;
            RecordAudit(actor, "TECHNICIAN", "MAINTENANCE", lockForMaintenance ? "Khóa bảo trì ô đỗ" : "Nghiệm thu & Mở lại ô đỗ", slot.SlotCode, $"Trạng thái mới: {slot.Status}");
            return (true, lockForMaintenance
                ? $"Đã khóa bảo trì vị trí {slot.SlotCode} (MAINTENANCE)."
                : $"Đã nghiệm thu (kèm ảnh) & mở lại vị trí {slot.SlotCode} ({slot.Status}) — đã gửi cho Quản lý ca.", slot);
        }
    }

    public (bool Ok, string Message, PricingConfig Config, PcccInspectionReport? Report) ConfirmPcccInspection(
        string? inspectorName,
        string? shiftWindow = null,
        List<string>? checklistItems = null,
        string? notes = null,
        string? proofImage = null)
    {
        lock (_lock)
        {
            var items = (checklistItems ?? []).Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).ToList();
            if (items.Count < 5)
                return (false, "Vui lòng kiểm tra và đánh dấu đầy đủ 5/5 hạng mục Checklist PCCC trước khi xác nhận.", GetPricingConfig(), null);
            if (string.IsNullOrWhiteSpace(proofImage))
                return (false, "Vui lòng đính kèm ảnh chụp minh chứng kiểm tra PCCC hiện trường trước khi gửi Quản lý ca.", GetPricingConfig(), null);

            var inspector = string.IsNullOrWhiteSpace(inspectorName) ? "Trần Kỹ Thuật" : inspectorName.Trim();
            var now = DateTimeOffset.UtcNow;
            _pricing.PcccBasementEvLock = true; // Luôn khóa cứng 24/7 theo luật PCCC
            _pricing.LastPcccCheckTime = now;
            _pricing.LastPcccInspector = inspector;

            var report = new PcccInspectionReport
            {
                Id = ++_nextPcccReportId,
                ReportCode = $"PCCC-{DateTime.Now:yyMMdd}-{_nextPcccReportId:D2}",
                InspectorName = inspector,
                ShiftWindow = string.IsNullOrWhiteSpace(shiftWindow) ? "Ca Sáng (06:00 - 14:00)" : shiftWindow.Trim(),
                ChecklistItems = items,
                ChecklistSummary = $"{items.Count}/5 hạng mục đạt chuẩn PCCC",
                Notes = string.IsNullOrWhiteSpace(notes) ? "Tầng hầm B1 thông thoáng, 16/16 cảm biến khói ổn định, đủ 06 bình chữa cháy Pin Lithium áp suất chuẩn." : notes.Trim(),
                ProofImage = proofImage,
                Status = "PENDING_REVIEW",
                CreatedAt = now
            };
            _pcccReports.Insert(0, report);

            RecordAudit(inspector, "TECHNICIAN", "PCCC", "Nộp biên bản Checklist PCCC ca trực", report.ReportCode, $"{report.ChecklistSummary} • Đính kèm ảnh minh chứng gửi Quản lý ca duyệt");
            return (true, $"Đã gửi Biên bản PCCC {report.ReportCode} ({report.ChecklistSummary} + ảnh minh chứng) tới Quản lý ca duyệt.", GetPricingConfig(), report);
        }
    }

    public (bool Ok, string Message, PcccInspectionReport? Report) ApprovePcccReport(long id, string? managerName, string? reviewNote)
    {
        lock (_lock)
        {
            var rpt = _pcccReports.FirstOrDefault(r => r.Id == id);
            if (rpt is null) return (false, "Không tìm thấy biên bản kiểm tra PCCC.", null);
            var mgr = string.IsNullOrWhiteSpace(managerName) ? "Võ Việt Thắng" : managerName.Trim();
            rpt.Status = "APPROVED";
            rpt.ReviewedBy = mgr;
            rpt.ReviewedAt = DateTimeOffset.UtcNow;
            rpt.ReviewNote = string.IsNullOrWhiteSpace(reviewNote) ? "Đã kiểm tra ảnh hiện trường & duyệt đạt chuẩn PCCC ca trực." : reviewNote.Trim();
            RecordAudit(mgr, "MANAGER", "PCCC", "Duyệt biên bản PCCC ca trực", rpt.ReportCode, $"Duyệt kiểm tra của {rpt.InspectorName} • {rpt.ReviewNote}");
            return (true, $"Quản lý ca đã duyệt biên bản PCCC {rpt.ReportCode}.", rpt);
        }
    }

    public (bool Ok, string Message, MaintenanceProof? Proof) ApproveMaintenanceProof(long id, string? managerName)
    {
        lock (_lock)
        {
            var p = _maintenanceProofs.FirstOrDefault(x => x.Id == id);
            if (p is null) return (false, "Không tìm thấy hồ sơ nghiệm thu kỹ thuật.", null);
            var mgr = string.IsNullOrWhiteSpace(managerName) ? "Võ Việt Thắng" : managerName.Trim();
            p.Status = "APPROVED";
            p.ReviewedBy = mgr;
            p.ReviewedAt = DateTimeOffset.UtcNow;
            RecordAudit(mgr, "MANAGER", "MAINTENANCE", "Duyệt ảnh nghiệm thu kỹ thuật", p.TargetCode, $"{p.ActionLabel} bởi {p.TechnicianName}");
            return (true, $"Đã duyệt nghiệm thu kỹ thuật cho {p.TargetCode}.", p);
        }
    }

    // =========================================================================
    // US15 (vovietthang11-ops): Quản lý ca — Điều phối sự cố liên kết nhân sự thực tế
    // =========================================================================
    public (bool Ok, string Message, IncidentReport? Incident) CreateIncident(string slotCode, string zoneCode, string title, string severity, string assignedTo, string? assignedUsername = null, string? actorName = null)
    {
        lock (_lock)
        {
            if (string.IsNullOrWhiteSpace(title))
                return (false, "Vui lòng nhập nội dung mô tả sự cố cần điều phối.", null);

            var actor = string.IsNullOrWhiteSpace(actorName) ? "Võ Việt Thắng" : actorName.Trim();
            User? targetUser = null;
            if (!string.IsNullOrWhiteSpace(assignedUsername))
                targetUser = _users.FirstOrDefault(u => u.Username.Equals(assignedUsername.Trim(), StringComparison.OrdinalIgnoreCase));
            targetUser ??= _users.FirstOrDefault(u => u.FullName.Equals((assignedTo ?? "").Trim(), StringComparison.OrdinalIgnoreCase));
            targetUser ??= _users.FirstOrDefault(u => u.Role == "TECHNICIAN");

            var inc = new IncidentReport
            {
                Id = ++_nextIncidentId,
                SlotCode = string.IsNullOrWhiteSpace(slotCode) ? "TOÀN BÃI" : slotCode.Trim().ToUpperInvariant(),
                ZoneCode = string.IsNullOrWhiteSpace(zoneCode) ? "ZONE-EV" : zoneCode.Trim().ToUpperInvariant(),
                Title = title.Trim(),
                Severity = string.IsNullOrWhiteSpace(severity) ? "MEDIUM" : severity.Trim().ToUpperInvariant(),
                Status = "OPEN",
                AssignedTo = targetUser?.FullName ?? (string.IsNullOrWhiteSpace(assignedTo) ? "Trần Kỹ Thuật" : assignedTo.Trim()),
                AssignedUsername = targetUser?.Username ?? "technician",
                AssignedRole = targetUser?.Role ?? "TECHNICIAN",
                CreatedAt = DateTimeOffset.UtcNow
            };
            _incidents.Insert(0, inc);
            RecordAudit(actor, "MANAGER", "INCIDENT", "Phát lệnh điều phối sự cố", inc.SlotCode, $"Giao cho {inc.AssignedTo} • {inc.Title}");
            return (true, $"Đã phát lệnh điều phối sự cố #{inc.Id} tại {inc.SlotCode} tới {inc.AssignedTo}.", inc);
        }
    }

    public (bool Ok, string Message, IncidentReport? Incident) ResolveIncident(long id, string? resolutionNote = null, string? proofImage = null, string? resolvedBy = null, bool requireProof = false)
    {
        lock (_lock)
        {
            var inc = _incidents.FirstOrDefault(i => i.Id == id);
            if (inc is null) return (false, "Không tìm thấy phiếu sự cố.", null);

            if (requireProof && string.IsNullOrWhiteSpace(proofImage))
                return (false, $"Vui lòng đính kèm ảnh chụp nghiệm thu khắc phục sự cố #{inc.Id} ({inc.SlotCode}) trước khi xác nhận hoàn tất.", inc);

            var actor = string.IsNullOrWhiteSpace(resolvedBy) ? inc.AssignedTo : resolvedBy.Trim();
            inc.Status = "RESOLVED";
            inc.ResolvedAt = DateTimeOffset.UtcNow;
            inc.ResolvedBy = actor;
            if (!string.IsNullOrWhiteSpace(resolutionNote)) inc.ResolutionNote = resolutionNote.Trim();
            if (!string.IsNullOrWhiteSpace(proofImage))
            {
                inc.ProofImage = proofImage;
                _maintenanceProofs.Insert(0, new MaintenanceProof
                {
                    Id = ++_nextMaintenanceProofId,
                    TargetType = "INCIDENT",
                    TargetCode = $"#{inc.Id} • {inc.SlotCode}",
                    ActionLabel = "Hoàn tất khắc phục sự cố",
                    TechnicianName = actor,
                    ResolutionNote = string.IsNullOrWhiteSpace(resolutionNote) ? $"Đã xử lý xong: {inc.Title}" : resolutionNote.Trim(),
                    ProofImage = proofImage,
                    Status = "PENDING_REVIEW",
                    CreatedAt = DateTimeOffset.UtcNow
                });
            }

            RecordAudit(actor, inc.AssignedRole, "INCIDENT", "Hoàn tất xử lý sự cố", inc.SlotCode, $"Đóng phiếu #{inc.Id} ({inc.Title}){(!string.IsNullOrWhiteSpace(inc.ResolutionNote) ? $" • Xử lý: {inc.ResolutionNote}" : "")}");
            return (true, $"Đã xác nhận hoàn tất sự cố #{inc.Id} ({inc.SlotCode}){(!string.IsNullOrWhiteSpace(proofImage) ? " kèm ảnh nghiệm thu gửi Quản lý ca" : "")}.", inc);
        }
    }

    // =========================================================================
    // US22 & US23 (vovietthang11-ops): Admin Cấu hình bảng giá kWh/phụ phí & 4 phân khu
    // =========================================================================
    public (bool Ok, string Message, PricingConfig Config) UpdatePricingConfig(
        int? evKwhRate, int? chargerIdleFeePerMin, double? overtimeMultiplier, int? motorbikeBlockRate)
    {
        lock (_lock)
        {
            if (evKwhRate.HasValue && evKwhRate.Value >= 1000) _pricing.EvKwhRate = evKwhRate.Value;
            if (chargerIdleFeePerMin.HasValue && chargerIdleFeePerMin.Value >= 0) _pricing.ChargerIdleFeePerMin = chargerIdleFeePerMin.Value;
            if (overtimeMultiplier.HasValue && overtimeMultiplier.Value >= 1.0 && overtimeMultiplier.Value <= 3.0) _pricing.OvertimeMultiplier = overtimeMultiplier.Value;
            if (motorbikeBlockRate.HasValue && motorbikeBlockRate.Value >= 1000) _pricing.MotorbikeBlockRate = motorbikeBlockRate.Value;

            RecordAudit("Nguyễn Phước Sang", "ADMIN", "PRICING", "Cấu hình bảng giá EV & Phụ phí", "GLOBAL_PRICING", $"EV: {_pricing.EvKwhRate:N0}đ/kWh • Chiếm trụ: {_pricing.ChargerIdleFeePerMin:N0}đ/p • Quá giờ: {_pricing.OvertimeMultiplier}x");
            return (true, $"Đã cập nhật cấu hình biểu phí: Điện EV {_pricing.EvKwhRate:N0}đ/kWh • Phụ phí trụ {_pricing.ChargerIdleFeePerMin:N0}đ/phút • Hệ số quá giờ {_pricing.OvertimeMultiplier}x.", GetPricingConfig());
        }
    }

    public (bool Ok, string Message, ParkingZone? Zone) UpdateZoneInfo(
        long id, int? hourlyRate, int? overnightRate, int? capacity, string? description, bool? isActive)
    {
        lock (_lock)
        {
            var zone = _zones.FirstOrDefault(z => z.Id == id);
            if (zone is null) return (false, "Không tìm thấy phân khu cần cập nhật.", null);

            if (hourlyRate.HasValue && hourlyRate.Value >= 5000) zone.HourlyRate = hourlyRate.Value;
            if (overnightRate.HasValue && overnightRate.Value >= 20000) zone.OvernightRate = overnightRate.Value;
            // Giữ cố định Capacity khớp đúng số ô vật lý của phân khu (37 / 65 / 40 / 8) để không lệch sơ đồ 150 ô
            zone.Capacity = _slots.Count(s => s.ZoneId == zone.Id);
            if (!string.IsNullOrWhiteSpace(description)) zone.Description = description.Trim();
            if (isActive.HasValue) zone.IsActive = isActive.Value;

            RecordAudit("Nguyễn Phước Sang", "ADMIN", "PRICING", "Cập nhật phân khu bãi xe", zone.ZoneCode, $"Giá giờ: {zone.HourlyRate:N0}đ • Qua đêm: {zone.OvernightRate:N0}đ • Trạng thái: {(zone.IsActive ? "Mở" : "Tạm ngưng")}");
            return (true, $"Đã cập nhật cấu hình phân khu {zone.ZoneCode} ({zone.HourlyRate:N0}đ/giờ • Trạng thái: {(zone.IsActive ? "Hoạt động" : "Tạm ngưng")}).", zone);
        }
    }

    // =========================================================================
    // US27 (Tiendat264): Xuất báo cáo Excel kẻ khung, lọc theo kỳ & có Tổng doanh thu
    // =========================================================================
    public string BuildAccountantExcelReport(DateTime? fromDate, DateTime? toDate)
    {
        lock (_lock)
        {
            var start = fromDate?.Date;
            var endExclusive = toDate?.Date.AddDays(1);

            bool InRange(DateTimeOffset dt)
            {
                var local = dt.ToLocalTime().Date;
                if (start.HasValue && local < start.Value) return false;
                if (endExclusive.HasValue && local >= endExclusive.Value) return false;
                return true;
            }

            var completedSessions = _sessions
                .Where(x => x.Status == "COMPLETED" && InRange(x.CheckOutTime ?? x.CheckInTime))
                .OrderByDescending(x => x.CheckOutTime ?? x.CheckInTime)
                .ToList();

            var passes = _monthlyPasses
                .Where(x => x.Status == "ACTIVE" && InRange(x.CreatedAt))
                .OrderByDescending(x => x.CreatedAt)
                .ToList();

            long sumBase = completedSessions.Sum(s => (long)s.BaseFee);
            long sumOvertime = completedSessions.Sum(s => (long)s.OvertimeFee);
            long sumEv = completedSessions.Sum(s => (long)(s.EvChargingFee + s.IdleFee));
            long sumTurn = completedSessions.Sum(s => (long)s.FeeAmount);
            long sumPass = passes.Sum(m => (long)m.TotalAmount);
            long grandTotal = sumTurn + sumPass;

            string periodLabel = (start, toDate) switch
            {
                (not null, not null) => $"Từ ngày {start:dd/MM/yyyy} đến ngày {toDate:dd/MM/yyyy}",
                (not null, null) => $"Từ ngày {start:dd/MM/yyyy} đến hiện tại",
                (null, not null) => $"Đến hết ngày {toDate:dd/MM/yyyy}",
                _ => "Toàn bộ kỳ báo cáo"
            };

            static string H(string? s)
            {
                var str = s ?? "";
                if (str.Length > 0 && (str[0] == '=' || str[0] == '+' || str[0] == '-' || str[0] == '@'))
                    str = "'" + str;
                return System.Net.WebUtility.HtmlEncode(str);
            }

            var sb = new StringBuilder();
            sb.AppendLine("<html xmlns:o='urn:schemas-microsoft-com:office:office' xmlns:x='urn:schemas-microsoft-com:office:excel' xmlns='http://www.w3.org/TR/REC-html40'>");
            sb.AppendLine("<head><meta charset='utf-8'><style>");
            sb.AppendLine("body { font-family: 'Segoe UI', Arial, sans-serif; font-size: 11pt; }");
            sb.AppendLine("table { border-collapse: collapse; width: 100%; }");
            sb.AppendLine("th, td { border: 1px solid #94A3B8; padding: 7px 10px; vertical-align: middle; }");
            sb.AppendLine(".title { font-size: 16pt; font-weight: bold; color: #08172E; border: none; text-align: center; padding: 10px; }");
            sb.AppendLine(".sub { font-size: 10.5pt; color: #334155; border: none; text-align: center; padding-bottom: 12px; }");
            sb.AppendLine(".hdr { background-color: #0D2549; color: #FFFFFF; font-weight: bold; text-align: center; }");
            sb.AppendLine(".num { text-align: right; mso-number-format:'\\#\\,\\#\\#0'; }");
            sb.AppendLine(".sum-hdr { background-color: #E2E8F0; font-weight: bold; color: #0F172A; }");
            sb.AppendLine(".grand { background-color: #08172E; color: #FFFFFF; font-weight: bold; font-size: 12pt; }");
            sb.AppendLine(".alt { background-color: #F8FAFC; }");
            sb.AppendLine("</style></head><body>");

            sb.AppendLine("<table>");
            sb.AppendLine("<tr><td colspan='10' class='title'>BÁO CÁO DOANH THU HỆ THỐNG BÃI ĐỖ XE &amp; TRẠM SẠC SMARTPARK</td></tr>");
            sb.AppendLine($"<tr><td colspan='10' class='sub'>Kỳ báo cáo: <b>{H(periodLabel)}</b> &nbsp;|&nbsp; Ngày lập: {DateTime.Now:dd/MM/yyyy HH:mm}</td></tr>");
            sb.AppendLine("<tr><td colspan='10' style='border:none;height:8px;'></td></tr>");

            // Bảng tóm tắt 4 nguồn thu
            sb.AppendLine("<tr><th colspan='4' class='hdr'>TỔNG HỢP THEO NGUỒN THU TRONG KỲ</th><th colspan='2' class='hdr'>SỐ LƯỢNG</th><th colspan='4' class='hdr'>THÀNH TIỀN (VNĐ)</th></tr>");
            sb.AppendLine($"<tr><td colspan='4'>1. Phí gửi xe theo lượt (Ô tô &amp; Xe máy)</td><td colspan='2' style='text-align:center;'>{completedSessions.Count} lượt</td><td colspan='4' class='num'>{sumBase:N0}</td></tr>");
            sb.AppendLine($"<tr class='alt'><td colspan='4'>2. Doanh thu điện sạc VinFast EV &amp; phí chiếm trụ</td><td colspan='2' style='text-align:center;'>{completedSessions.Count(s => s.EvChargingFee + s.IdleFee > 0)} lượt EV</td><td colspan='4' class='num'>{sumEv:N0}</td></tr>");
            sb.AppendLine($"<tr><td colspan='4'>3. Phụ phí đỗ quá giờ đặt trước (1.5x)</td><td colspan='2' style='text-align:center;'>{completedSessions.Count(s => s.OvertimeFee > 0)} lượt</td><td colspan='4' class='num'>{sumOvertime:N0}</td></tr>");
            sb.AppendLine($"<tr class='alt'><td colspan='4'>4. Doanh thu Gói vé tháng cố định chỗ</td><td colspan='2' style='text-align:center;'>{passes.Count} hợp đồng</td><td colspan='4' class='num'>{sumPass:N0}</td></tr>");
            sb.AppendLine($"<tr class='grand'><td colspan='6'>TỔNG CỘNG DOANH THU TRONG KỲ</td><td colspan='4' class='num'>{grandTotal:N0} VNĐ</td></tr>");
            sb.AppendLine("<tr><td colspan='10' style='border:none;height:14px;'></td></tr>");

            // Bảng chi tiết từng chứng từ
            sb.AppendLine("<tr>");
            sb.AppendLine("<th class='hdr'>STT</th><th class='hdr'>Loại doanh thu</th><th class='hdr'>Mã chứng từ</th><th class='hdr'>Biển số xe</th><th class='hdr'>Vị trí ô</th><th class='hdr'>Khách hàng</th><th class='hdr'>Thời gian</th><th class='hdr'>Phương thức</th><th class='hdr'>Số tiền (VNĐ)</th><th class='hdr'>Chi tiết / Ghi chú</th>");
            sb.AppendLine("</tr>");

            int stt = 0;
            foreach (var s in completedSessions)
            {
                stt++;
                var cls = stt % 2 == 0 ? " class='alt'" : "";
                sb.AppendLine($"<tr{cls}>");
                sb.AppendLine($"<td style='text-align:center;'>{stt}</td>");
                sb.AppendLine($"<td>{H(s.EvChargingFee > 0 ? "Gửi xe & Sạc EV" : "Gửi xe theo lượt")}</td>");
                sb.AppendLine($"<td>{H(s.QrToken)}</td>");
                sb.AppendLine($"<td>{H(s.LicensePlate)}</td>");
                sb.AppendLine($"<td style='text-align:center;'>{H(s.SlotCode)}</td>");
                sb.AppendLine($"<td>{H(s.CustomerName)}</td>");
                sb.AppendLine($"<td style='text-align:center;'>{(s.CheckOutTime ?? s.CheckInTime).ToLocalTime():dd/MM/yyyy HH:mm}</td>");
                sb.AppendLine($"<td style='text-align:center;'>{H(s.PaymentMethod == "QR_TRANSFER" ? "Chuyển khoản QR" : "Tiền mặt")}</td>");
                sb.AppendLine($"<td class='num'>{s.FeeAmount:N0}</td>");
                sb.AppendLine($"<td>{H(s.Notes)}</td>");
                sb.AppendLine("</tr>");
            }

            foreach (var m in passes)
            {
                stt++;
                var cls = stt % 2 == 0 ? " class='alt'" : "";
                sb.AppendLine($"<tr{cls}>");
                sb.AppendLine($"<td style='text-align:center;'>{stt}</td>");
                sb.AppendLine($"<td>{H($"Gói vé tháng ({m.Months} tháng)")}</td>");
                sb.AppendLine($"<td>{H(m.PassCode)}</td>");
                sb.AppendLine($"<td>{H(m.LicensePlate)}</td>");
                sb.AppendLine($"<td style='text-align:center;'>{H(m.SlotCode)}</td>");
                sb.AppendLine($"<td>{H(m.CustomerName)}</td>");
                sb.AppendLine($"<td style='text-align:center;'>{m.CreatedAt.ToLocalTime():dd/MM/yyyy HH:mm}</td>");
                sb.AppendLine("<td style='text-align:center;'>Chuyển khoản Vé tháng</td>");
                sb.AppendLine($"<td class='num'>{m.TotalAmount:N0}</td>");
                sb.AppendLine($"<td>{H($"Khóa cố định {m.ZoneCode} • Ưu đãi -{m.DiscountPercent}%")}</td>");
                sb.AppendLine("</tr>");
            }

            if (stt == 0)
            {
                sb.AppendLine("<tr><td colspan='10' style='text-align:center;color:#64748B;'>Không phát sinh giao dịch nào trong kỳ báo cáo đã chọn.</td></tr>");
            }

            sb.AppendLine($"<tr class='grand'><td colspan='8' style='text-align:right;'>TỔNG CỘNG DOANH THU ({stt} chứng từ):</td><td class='num'>{grandTotal:N0}</td><td>VNĐ</td></tr>");
            sb.AppendLine("</table></body></html>");
            return sb.ToString();
        }
    }

    // =========================================================================
    // US32 (PSang275): Quản lý danh sách tài khoản người dùng & phân quyền 6 vai trò (Chỉ 1 Admin)
    // =========================================================================
    private static readonly HashSet<string> ValidAssignableRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "MANAGER", "GATE_STAFF", "ACCOUNTANT", "TECHNICIAN", "CUSTOMER"
    };

    public (bool Ok, string Message, User? User) CreateUser(
        string username, string fullName, string? phone, string? email, string role, string? password)
    {
        lock (_lock)
        {
            var cleanUser = (username ?? "").Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(cleanUser) || cleanUser.Length < 3)
                return (false, "Tên đăng nhập phải có ít nhất 3 ký tự.", null);

            if (_users.Any(u => u.Username.Equals(cleanUser, StringComparison.OrdinalIgnoreCase)))
                return (false, $"Tên đăng nhập \"{cleanUser}\" đã tồn tại trên hệ thống.", null);

            var normalizedRole = (role ?? "CUSTOMER").Trim().ToUpperInvariant();
            if (normalizedRole == "ADMIN")
                return (false, "Hệ thống chỉ cho phép duy nhất 01 tài khoản Quản trị viên (ADMIN). Không thể tạo thêm Admin.", null);

            if (!ValidAssignableRoles.Contains(normalizedRole)) normalizedRole = "CUSTOMER";

            var newUser = new User
            {
                Id = ++_nextUserId,
                Username = cleanUser,
                PasswordHash = string.IsNullOrWhiteSpace(password) ? "123456" : password.Trim(),
                FullName = string.IsNullOrWhiteSpace(fullName) ? cleanUser : fullName.Trim(),
                Phone = string.IsNullOrWhiteSpace(phone) ? "0901234567" : phone.Trim(),
                Email = string.IsNullOrWhiteSpace(email) ? $"{cleanUser}@smartpark.vn" : email.Trim(),
                Role = normalizedRole,
                Status = "ACTIVE",
                CreatedAt = DateTimeOffset.UtcNow
            };

            _users.Add(newUser);
            RecordAudit("Nguyễn Phước Sang", "ADMIN", "USER", "Tạo tài khoản mới", newUser.Username, $"Họ tên: {newUser.FullName} • Vai trò: {newUser.Role}");
            return (true, $"Đã tạo tài khoản \"{newUser.Username}\" với vai trò {newUser.Role}.", newUser);
        }
    }

    public (bool Ok, string Message, User? User) UpdateUserRoleAndStatus(
        long id, string? fullName, string? phone, string? role, string? status)
    {
        lock (_lock)
        {
            var user = _users.FirstOrDefault(u => u.Id == id);
            if (user is null) return (false, "Không tìm thấy tài khoản người dùng.", null);

            if (!string.IsNullOrWhiteSpace(fullName)) user.FullName = fullName.Trim();
            if (!string.IsNullOrWhiteSpace(phone)) user.Phone = phone.Trim();

            if (!string.IsNullOrWhiteSpace(status))
            {
                var normalizedStatus = status.Trim().ToUpperInvariant();
                if (normalizedStatus is "ACTIVE" or "LOCKED")
                {
                    if (user.Username.Equals("admin", StringComparison.OrdinalIgnoreCase) && normalizedStatus == "LOCKED")
                        return (false, "Không thể khóa tài khoản Quản trị viên gốc (admin).", null);
                    user.Status = normalizedStatus;
                }
            }

            RecordAudit("Nguyễn Phước Sang", "ADMIN", "USER", "Cập nhật trạng thái tài khoản", user.Username, $"Vai trò: {user.Role} • Trạng thái: {user.Status}");
            return (true, $"Đã cập nhật trạng thái tài khoản \"{user.Username}\" ({user.Status}).", user);
        }
    }

    public (bool Ok, string Message) DeleteUser(long id)
    {
        lock (_lock)
        {
            var user = _users.FirstOrDefault(u => u.Id == id);
            if (user is null) return (false, "Không tìm thấy tài khoản cần xóa.");
            if (user.Username.Equals("admin", StringComparison.OrdinalIgnoreCase))
                return (false, "Không thể xóa tài khoản Quản trị viên gốc (admin).");
            _users.Remove(user);
            _shiftAssignments.RemoveAll(s => s.StaffUsername.Equals(user.Username, StringComparison.OrdinalIgnoreCase));
            RecordAudit("Nguyễn Phước Sang", "ADMIN", "USER", "Xóa tài khoản", user.Username, $"Đã xóa tài khoản {user.FullName} ({user.Role}) và gỡ lịch phân ca liên quan");
            return (true, $"Đã xóa tài khoản \"{user.Username}\".");
        }
    }

    // =========================================================================
    // SPRINT 4: US35 Kiểm đếm & Bàn giao ca 3 trạng thái (Không thẻ từ, 3 thiết bị QR thật)
    // =========================================================================
    public (bool Ok, string Message, ShiftHandover? Handover) SubmitShiftHandover(
        string? submittedBy,
        string? submittedRole,
        string? notes,
        string? submittedUsername = null,
        string? shiftWindow = null,
        int? actualCashTotal = null,
        string? varianceReason = null,
        int? pettyCashHandover = null,
        bool? barrierOk = null,
        string? barrierNote = null,
        bool? qrScannerOk = null,
        string? qrScannerNote = null,
        bool? walkiePrinterOk = null,
        string? walkiePrinterNote = null)
    {
        lock (_lock)
        {
            var today = DateTimeOffset.UtcNow.ToLocalTime().Date;
            var todayCompleted = _sessions.Where(s => s.Status == "COMPLETED" && (s.CheckOutTime ?? s.CheckInTime).ToLocalTime().Date == today).ToList();
            int cashTotal = todayCompleted.Where(s => s.PaymentMethod == "CASH").Sum(s => s.FeeAmount);
            int qrTotal = todayCompleted.Where(s => s.PaymentMethod != "CASH").Sum(s => s.FeeAmount);
            int activeCount = _sessions.Count(s => s.Status == "ACTIVE");
            int openInc = _incidents.Count(i => i.Status == "OPEN");

            int actualCash = actualCashTotal ?? cashTotal;
            int variance = actualCash - cashTotal;
            var cleanReason = (varianceReason ?? "").Trim();

            if (variance != 0 && string.IsNullOrWhiteSpace(cleanReason))
            {
                return (false, $"Tiền thu thực tế đang lệch {(variance > 0 ? "+" : "")}{variance:N0}đ so với hệ thống ({cashTotal:N0}đ). Vui lòng nhập Lý do lệch bắt buộc.", null);
            }

            var actor = string.IsNullOrWhiteSpace(submittedBy) ? "Đoàn Tiến Đạt" : submittedBy.Trim();
            var actorUser = (submittedUsername ?? "").Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(actorUser))
            {
                actorUser = _users.FirstOrDefault(u => u.FullName.Equals(actor, StringComparison.OrdinalIgnoreCase))?.Username ?? "gate_staff";
            }
            var role = string.IsNullOrWhiteSpace(submittedRole) ? "GATE_STAFF" : submittedRole.Trim().ToUpperInvariant();
            if (role == "GATE_STAFF")
            {
                var unresolved = _shiftHandovers.FirstOrDefault(h => h.Status is "PENDING_ACK" or "DISPUTED");
                if (unresolved is not null)
                {
                    return (false, $"Đang có phiếu bàn giao ca {unresolved.ShiftCode} chưa hoàn tất xác nhận/phân xử ({unresolved.Status}). Vui lòng xử lý xong trước khi lập phiếu mới.", unresolved);
                }
            }
            var code = $"CA-{DateTime.Now:yyMMdd}-{++_nextHandoverId:D2}";
            var windowText = string.IsNullOrWhiteSpace(shiftWindow) ? "Ca Sáng (06:00 - 14:00)" : shiftWindow.Trim();

            bool bOk = barrierOk ?? true;
            bool qrOk = qrScannerOk ?? true;
            bool wpOk = walkiePrinterOk ?? true;

            var handover = new ShiftHandover
            {
                Id = _nextHandoverId,
                ShiftCode = code,
                SubmittedUsername = actorUser,
                SubmittedBy = actor,
                SubmittedRole = role,
                ShiftWindow = windowText,
                CashTotal = cashTotal,
                ActualCashTotal = actualCash,
                CashVariance = variance,
                VarianceReason = cleanReason,
                PettyCashHandover = Math.Max(0, pettyCashHandover ?? 500000),
                QrTransferTotal = qrTotal,
                BarrierOk = bOk,
                BarrierNote = bOk ? "" : (string.IsNullOrWhiteSpace(barrierNote) ? "Barrier cần kiểm tra kỹ thuật" : barrierNote.Trim()),
                QrScannerOk = qrOk,
                QrScannerNote = qrOk ? "" : (string.IsNullOrWhiteSpace(qrScannerNote) ? "Camera / Máy quét QR cần kiểm tra" : qrScannerNote.Trim()),
                WalkiePrinterOk = wpOk,
                WalkiePrinterNote = wpOk ? "" : (string.IsNullOrWhiteSpace(walkiePrinterNote) ? "Bộ đàm / Máy in vé QR cần kiểm tra" : walkiePrinterNote.Trim()),
                CompletedTurns = todayCompleted.Count,
                ActiveVehiclesCount = activeCount,
                OpenIncidentsCount = openInc,
                Status = role == "MANAGER" ? "ACKNOWLEDGED" : "PENDING_ACK",
                AcknowledgedBy = role == "MANAGER" ? actor : null,
                AcknowledgedAt = role == "MANAGER" ? DateTimeOffset.UtcNow : null,
                Notes = string.IsNullOrWhiteSpace(notes) ? "Bàn giao ca đầy đủ tiền mặt, quỹ tiền lẻ và thiết bị cổng" : notes.Trim(),
                CreatedAt = DateTimeOffset.UtcNow
            };
            _shiftHandovers.Insert(0, handover);

            // Chuyển ca làm việc của NV vừa chốt ca sang OFF (hết ca) để đảm bảo liên kết chặt phân ca -> nhận ca
            if (role == "GATE_STAFF")
            {
                foreach (var sa in _shiftAssignments.Where(s => s.StaffUsername.Equals(actorUser, StringComparison.OrdinalIgnoreCase) && s.Status == "ON_DUTY"))
                {
                    sa.Status = "OFF";
                    sa.UpdatedAt = DateTimeOffset.UtcNow;
                }
            }

            string varText = variance == 0 ? "Khớp 100%" : $"Lệch {(variance > 0 ? "+" : "")}{variance:N0}đ ({cleanReason})";
            RecordAudit(actor, role, "HANDOVER", "Chốt ca & Chờ NV ca sau nhận", code, $"Tiền hệ thống: {cashTotal:N0}đ • Thực tế: {actualCash:N0}đ ({varText}) • Tiền lẻ: {handover.PettyCashHandover:N0}đ");
            return (true, role == "MANAGER"
                ? $"Đã xác nhận chốt ca quản lý {code} (Tiền thực tế: {actualCash:N0}đ • {varText})."
                : $"Đã gửi bàn giao ca {code} sang trạng thái Chờ NV ca sau nhận (Tiền thực tế: {actualCash:N0}đ • {varText}).", handover);
        }
    }

    private static string GetExpectedPreviousShift(string shiftType) => (shiftType ?? "MORNING").Trim().ToUpperInvariant() switch
    {
        "MORNING" => "NIGHT",
        "AFTERNOON" => "MORNING",
        "NIGHT" => "AFTERNOON",
        _ => "NIGHT"
    };

    private static string? InferShiftTypeFromWindow(string? shiftWindow)
    {
        var w = (shiftWindow ?? "").Trim();
        if (string.IsNullOrWhiteSpace(w)) return null;
        if (w.Contains("Sáng", StringComparison.OrdinalIgnoreCase) || w.Contains("06:00 - 14:00", StringComparison.OrdinalIgnoreCase)) return "MORNING";
        if (w.Contains("Chiều", StringComparison.OrdinalIgnoreCase) || w.Contains("14:00 - 22:00", StringComparison.OrdinalIgnoreCase)) return "AFTERNOON";
        if (w.Contains("Đêm", StringComparison.OrdinalIgnoreCase) || w.Contains("22:00 - 06:00", StringComparison.OrdinalIgnoreCase)) return "NIGHT";
        return null;
    }

    private static (bool Ok, string ReasonCode, string CurrentShiftLabel, string Message) CheckShiftTimeWindow(string shiftType, DateTime localNow)
    {
        int mins = localNow.Hour * 60 + localNow.Minute;
        string nowStr = localNow.ToString("HH:mm");
        string currentShift = mins >= 6 * 60 && mins < 14 * 60
            ? "Ca Sáng (06:00 - 14:00)"
            : (mins >= 14 * 60 && mins < 22 * 60 ? "Ca Chiều (14:00 - 22:00)" : "Ca Đêm (22:00 - 06:00)");

        var clean = (shiftType ?? "MORNING").Trim().ToUpperInvariant();
        if (clean == "MORNING")
        {
            if (mins >= 5 * 60 + 45 && mins < 14 * 60)
                return (true, "OK", currentShift, "");
            if (mins < 5 * 60 + 45)
                return (false, "TOO_EARLY", currentShift, $"Chưa đến giờ vào Ca Sáng (06:00 - 14:00). Hiện tại là {nowStr} ({currentShift}); hệ thống chỉ mở nhận ca sớm tối đa 15 phút (từ 05:45).");
            return (false, "EXPIRED", currentShift, $"Đã qua khung giờ Ca Sáng (06:00 - 14:00). Hiện tại là {nowStr} (đang trong {currentShift}), không thể xác nhận nhận ca hoặc vận hành cổng ngoài giờ trực.");
        }
        if (clean == "AFTERNOON")
        {
            if (mins >= 13 * 60 + 45 && mins < 22 * 60)
                return (true, "OK", currentShift, "");
            if (mins < 13 * 60 + 45)
                return (false, "TOO_EARLY", currentShift, $"Chưa đến giờ vào Ca Chiều (14:00 - 22:00). Hiện tại là {nowStr} ({currentShift}); hệ thống chỉ mở nhận ca sớm tối đa 15 phút (từ 13:45).");
            return (false, "EXPIRED", currentShift, $"Đã qua khung giờ Ca Chiều (14:00 - 22:00). Hiện tại là {nowStr} (đang trong {currentShift}), không thể xác nhận nhận ca hoặc vận hành cổng ngoài giờ trực.");
        }
        // NIGHT (22:00 - 06:00, mở sớm từ 21:45)
        if (mins >= 21 * 60 + 45 || mins < 6 * 60)
            return (true, "OK", currentShift, "");
        if (mins < 14 * 60)
            return (false, "EXPIRED", currentShift, $"Đã kết thúc khung giờ Ca Đêm (22:00 - 06:00). Hiện tại là {nowStr} (đang trong {currentShift}), không thể nhận ca ngoài giờ trực.");
        return (false, "TOO_EARLY", currentShift, $"Chưa đến giờ vào Ca Đêm (22:00 - 06:00). Hiện tại là {nowStr} ({currentShift}); hệ thống chỉ mở nhận ca sớm tối đa 15 phút (từ 21:45).");
    }

    public (bool Ok, string Message, ShiftHandover? Handover) AcknowledgeShiftHandover(long id, string? acknowledgedBy, string? acknowledgedUsername = null)
    {
        lock (_lock)
        {
            var ho = _shiftHandovers.FirstOrDefault(h => h.Id == id);
            if (ho is null) return (false, "Không tìm thấy bản ghi bàn giao ca.", null);
            if (ho.Status is "ACKNOWLEDGED" or "RESOLVED_BY_MANAGER")
                return (true, $"Ca {ho.ShiftCode} đã được xác nhận trước đó bởi {ho.AcknowledgedBy}.", ho);

            var ackName = string.IsNullOrWhiteSpace(acknowledgedBy) ? "Đoàn Tiến Đạt" : acknowledgedBy.Trim();
            var ackUser = (acknowledgedUsername ?? "").Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(ackUser))
            {
                ackUser = _users.FirstOrDefault(u => u.FullName.Equals(ackName, StringComparison.OrdinalIgnoreCase))?.Username ?? "";
            }

            // Chặn tuyệt đối người vừa bàn giao ca tự xác nhận nhận ca của chính mình!
            if ((!string.IsNullOrWhiteSpace(ackUser) && ackUser.Equals(ho.SubmittedUsername, StringComparison.OrdinalIgnoreCase)) ||
                ackName.Equals(ho.SubmittedBy, StringComparison.OrdinalIgnoreCase))
            {
                return (false, "Người bàn giao ca không thể tự xác nhận nhận ca của chính mình. Vui lòng đợi NV ca kế tiếp đăng nhập xác nhận.", ho);
            }

            // Ràng buộc chặt PA 1 + Giờ thực tế: chỉ cho phép NV có lịch trực ĐÚNG KHUNG CA HIỆN TẠI (cho sớm tối đa 15p) xác nhận nhận ca!
            StaffShiftAssignment? matchedShift = null;
            if (!string.IsNullOrWhiteSpace(ackUser))
            {
                var activeShifts = _shiftAssignments
                    .Where(s => s.StaffUsername.Equals(ackUser, StringComparison.OrdinalIgnoreCase) && s.Status != "OFF")
                    .ToList();
                if (activeShifts.Count == 0)
                    return (false, $"Tài khoản {ackName} hiện chưa được Quản lý ca phân ca trực hoặc đang ở trạng thái Nghỉ ca (OFF).", ho);

                var nowLocal = DateTime.Now;
                matchedShift = activeShifts.FirstOrDefault(s => CheckShiftTimeWindow(s.ShiftType, nowLocal).Ok);
                if (matchedShift is null)
                {
                    var check = CheckShiftTimeWindow(activeShifts[0].ShiftType, nowLocal);
                    return (false, check.Message, ho);
                }

                // Kiểm tra đúng thứ tự ca liền kề: Ca Đêm -> Ca Sáng -> Ca Chiều -> Ca Đêm
                var hoShiftType = InferShiftTypeFromWindow(ho.ShiftWindow);
                var expectedPrev = GetExpectedPreviousShift(matchedShift.ShiftType);
                if (hoShiftType is not null && !hoShiftType.Equals(expectedPrev, StringComparison.OrdinalIgnoreCase))
                {
                    return (false, $"Sai thứ tự ca bàn giao: {matchedShift.ShiftLabel} chỉ được nhận bàn giao từ {GetShiftLabel(expectedPrev)}, không thể nhận phiếu của {ho.ShiftWindow}.", ho);
                }
            }

            ho.Status = "ACKNOWLEDGED";
            ho.AcknowledgedBy = ackName;
            ho.AcknowledgedAt = DateTimeOffset.UtcNow;

            // Tự động kích hoạt trạng thái ON_DUTY (Đang trực ca) cho NV vừa xác nhận nhận ca
            if (matchedShift is not null)
            {
                matchedShift.Status = "ON_DUTY";
                matchedShift.UpdatedAt = DateTimeOffset.UtcNow;
            }

            RecordAudit(ho.AcknowledgedBy, "GATE_STAFF", "HANDOVER", "NV ca sau xác nhận nhận ca", ho.ShiftCode, $"Nhận bàn giao từ {ho.SubmittedBy} • Tiền lẻ {ho.PettyCashHandover:N0}đ");
            return (true, $"Đã xác nhận nhận ca {ho.ShiftCode} & mở ca làm việc mới cho {ho.AcknowledgedBy}.", ho);
        }
    }

    // NV ca sau từ chối nhận ca / báo sai lệch -> chuyển DISPUTED để Quản lý ca can thiệp phân xử
    public (bool Ok, string Message, ShiftHandover? Handover) DisputeShiftHandover(long id, string? disputedBy, string? disputeReason, string? disputedUsername = null)
    {
        lock (_lock)
        {
            var ho = _shiftHandovers.FirstOrDefault(h => h.Id == id);
            if (ho is null) return (false, "Không tìm thấy bản ghi bàn giao ca.", null);
            var reason = (disputeReason ?? "").Trim();
            if (string.IsNullOrWhiteSpace(reason))
                return (false, "Vui lòng nhập lý do báo sai lệch / từ chối nhận ca để Quản lý ca nắm rõ tình hình.", null);

            var actor = string.IsNullOrWhiteSpace(disputedBy) ? "Đoàn Tiến Đạt" : disputedBy.Trim();
            var actorUser = (disputedUsername ?? "").Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(actorUser))
            {
                actorUser = _users.FirstOrDefault(u => u.FullName.Equals(actor, StringComparison.OrdinalIgnoreCase))?.Username ?? "";
            }
            if ((!string.IsNullOrWhiteSpace(actorUser) && actorUser.Equals(ho.SubmittedUsername, StringComparison.OrdinalIgnoreCase)) ||
                actor.Equals(ho.SubmittedBy, StringComparison.OrdinalIgnoreCase))
            {
                return (false, "Người bàn giao ca không thể tự từ chối phiếu của chính mình.", ho);
            }

            if (!string.IsNullOrWhiteSpace(actorUser))
            {
                var activeShifts = _shiftAssignments
                    .Where(s => s.StaffUsername.Equals(actorUser, StringComparison.OrdinalIgnoreCase) && s.Status != "OFF")
                    .ToList();
                var nowLocal = DateTime.Now;
                if (activeShifts.Count == 0 || !activeShifts.Any(s => CheckShiftTimeWindow(s.ShiftType, nowLocal).Ok))
                {
                    var msg = activeShifts.Count == 0
                        ? $"Tài khoản {actor} chưa có lịch trực ca đang hiệu lực."
                        : CheckShiftTimeWindow(activeShifts[0].ShiftType, nowLocal).Message;
                    return (false, msg, ho);
                }
            }

            ho.Status = "DISPUTED";
            ho.DisputedBy = actor;
            ho.DisputeReason = reason;
            ho.DisputedAt = DateTimeOffset.UtcNow;

            RecordAudit(ho.DisputedBy, "GATE_STAFF", "HANDOVER", "Từ chối nhận ca (Báo sai lệch)", ho.ShiftCode, $"Từ chối bàn giao của {ho.SubmittedBy} • Lý do: {reason}");
            return (true, $"Đã ghi nhận báo sai lệch cho ca {ho.ShiftCode} và gửi cảnh báo yêu cầu Quản lý ca can thiệp phân xử.", ho);
        }
    }

    // Quản lý ca chỉ can thiệp khi NV ca sau từ chối / báo sai lệch (DISPUTED)
    public (bool Ok, string Message, ShiftHandover? Handover) ResolveDisputedHandover(long id, string? managerName, string? resolutionNote)
    {
        lock (_lock)
        {
            var ho = _shiftHandovers.FirstOrDefault(h => h.Id == id);
            if (ho is null) return (false, "Không tìm thấy bản ghi bàn giao ca.", null);
            if (ho.Status != "DISPUTED")
                return (false, "Quản lý ca chỉ can thiệp phân xử khi NV ca sau từ chối nhận ca (DISPUTED).", ho);

            var mgr = string.IsNullOrWhiteSpace(managerName) ? "Võ Việt Thắng" : managerName.Trim();
            var note = string.IsNullOrWhiteSpace(resolutionNote)
                ? "Quản lý ca đã kiểm tra đối chiếu thực tế, chốt hướng xử lý sai lệch và mở ca mới."
                : resolutionNote.Trim();

            ho.Status = "RESOLVED_BY_MANAGER";
            ho.AcknowledgedBy = mgr;
            ho.AcknowledgedAt = DateTimeOffset.UtcNow;
            ho.ManagerResolutionNote = note;

            // Mở khóa ca trực (ON_DUTY) cho nhân sự vừa báo tranh chấp để vào làm việc
            var nextStaff = _users.FirstOrDefault(u => u.FullName.Equals(ho.DisputedBy ?? "", StringComparison.OrdinalIgnoreCase));
            if (nextStaff is not null)
            {
                var sa = _shiftAssignments.FirstOrDefault(s => s.StaffUsername.Equals(nextStaff.Username, StringComparison.OrdinalIgnoreCase) && s.Status != "OFF");
                if (sa is not null) { sa.Status = "ON_DUTY"; sa.UpdatedAt = DateTimeOffset.UtcNow; }
            }

            RecordAudit(mgr, "MANAGER", "HANDOVER", "Quản lý can thiệp phân xử bàn giao", ho.ShiftCode, $"Xử lý từ chối của {ho.DisputedBy}: {note}");
            return (true, $"Quản lý ca đã hoàn tất phân xử & mở ca mới cho {ho.ShiftCode}.", ho);
        }
    }

    // Xử lý tình huống thực tế: Ca trước quên bàn giao (không có phiếu PENDING_ACK) -> NV ca mới tự kiểm đếm quỹ lẻ + 3 thiết bị để mở ca hoặc báo Quản lý ca
    public (bool Ok, string Message, ShiftHandover? Handover) StartShiftWithoutHandover(
        string? staffUsername,
        string? staffName,
        int actualPettyCash,
        bool barrierOk,
        bool qrScannerOk,
        bool walkiePrinterOk,
        string? issueNotes,
        bool reportIncidentToManager)
    {
        lock (_lock)
        {
            var unresolvedDispute = _shiftHandovers.FirstOrDefault(h => h.Status == "DISPUTED");
            if (unresolvedDispute is not null)
                return (false, $"Hiện đang có phiếu bàn giao tranh chấp {unresolvedDispute.ShiftCode} chờ Quản lý ca phân xử.", unresolvedDispute);

            var cleanUser = (staffUsername ?? "").Trim().ToLowerInvariant();
            var matchedUser = _users.FirstOrDefault(u => u.Username.Equals(cleanUser, StringComparison.OrdinalIgnoreCase));
            var actorName = !string.IsNullOrWhiteSpace(staffName)
                ? staffName.Trim()
                : (matchedUser?.FullName ?? "Nhân viên Trực Cổng");

            var activeShifts = _shiftAssignments
                .Where(s => s.StaffUsername.Equals(cleanUser, StringComparison.OrdinalIgnoreCase) && s.Status != "OFF")
                .ToList();
            if (activeShifts.Count == 0)
                return (false, $"Tài khoản {actorName} hiện chưa được Quản lý ca phân ca trực hoặc đang ở trạng thái Nghỉ ca (OFF).", null);

            var nowLocal = DateTime.Now;
            var matchedShift = activeShifts.FirstOrDefault(s => CheckShiftTimeWindow(s.ShiftType, nowLocal).Ok);
            if (matchedShift is null)
            {
                var check = CheckShiftTimeWindow(activeShifts[0].ShiftType, nowLocal);
                return (false, check.Message, null);
            }

            // Chỉ chặn nếu đang có phiếu PENDING_ACK từ ĐÚNG ca liền trước
            var expectedPrevShift = GetExpectedPreviousShift(matchedShift.ShiftType);
            var matchingPending = _shiftHandovers.FirstOrDefault(h =>
                h.Status == "PENDING_ACK" &&
                (InferShiftTypeFromWindow(h.ShiftWindow) ?? expectedPrevShift).Equals(expectedPrevShift, StringComparison.OrdinalIgnoreCase));
            if (matchingPending is not null)
                return (false, $"Hiện đã có phiếu bàn giao {matchingPending.ShiftCode} từ {matchingPending.ShiftWindow}. Vui lòng xác nhận nhận phiếu bàn giao này trước khi mở ca.", matchingPending);

            var cleanNotes = (issueNotes ?? "").Trim();
            if (reportIncidentToManager && string.IsNullOrWhiteSpace(cleanNotes))
                return (false, "Vui lòng nhập chi tiết tình trạng thiếu quỹ hoặc hỏng thiết bị để gửi Quản lý ca can thiệp.", null);

            // Tự động đóng (OFF) các ca Trực cổng cũ vẫn đang treo ON_DUTY ngoài khung giờ (NV ca trước quên chốt ca)
            var staleGateShifts = _shiftAssignments
                .Where(s => s.StaffRole == "GATE_STAFF"
                    && !s.StaffUsername.Equals(cleanUser, StringComparison.OrdinalIgnoreCase)
                    && s.Status == "ON_DUTY"
                    && !CheckShiftTimeWindow(s.ShiftType, nowLocal).Ok)
                .ToList();
            foreach (var stale in staleGateShifts)
            {
                stale.Status = "OFF";
                stale.UpdatedAt = DateTimeOffset.UtcNow;
            }
            var forgotStaff = staleGateShifts.FirstOrDefault();

            var today = DateTimeOffset.UtcNow.ToLocalTime().Date;
            var todayCompleted = _sessions.Where(s => s.Status == "COMPLETED" && (s.CheckOutTime ?? s.CheckInTime).ToLocalTime().Date == today).ToList();
            int cashTotal = todayCompleted.Where(s => s.PaymentMethod == "CASH").Sum(s => s.FeeAmount);
            int qrTotal = todayCompleted.Where(s => s.PaymentMethod != "CASH").Sum(s => s.FeeAmount);
            int activeCount = _sessions.Count(s => s.Status == "ACTIVE");
            int openInc = _incidents.Count(i => i.Status == "OPEN");

            var code = $"CA-{DateTime.Now:yyMMdd}-{++_nextHandoverId:D2}";
            var nowUtc = DateTimeOffset.UtcNow;
            var prevLabel = forgotStaff is not null
                ? $"{forgotStaff.StaffName} (Quên chốt {forgotStaff.ShiftLabel})"
                : "Ca trước (Quên lập phiếu bàn giao)";

            var ho = new ShiftHandover
            {
                Id = _nextHandoverId,
                ShiftCode = code,
                SubmittedUsername = forgotStaff?.StaffUsername ?? "system",
                SubmittedBy = prevLabel,
                SubmittedRole = "GATE_STAFF",
                ShiftWindow = forgotStaff is not null ? $"{forgotStaff.ShiftLabel} — Quên bàn giao" : "Ca trước chưa bàn giao",
                CashTotal = cashTotal,
                ActualCashTotal = cashTotal,
                CashVariance = 0,
                VarianceReason = "",
                PettyCashHandover = Math.Max(0, actualPettyCash),
                QrTransferTotal = qrTotal,
                BarrierOk = barrierOk,
                BarrierNote = barrierOk ? "" : "Ghi nhận lỗi Barrier khi nhận máy đầu ca",
                QrScannerOk = qrScannerOk,
                QrScannerNote = qrScannerOk ? "" : "Ghi nhận lỗi Camera / Máy quét QR khi nhận máy đầu ca",
                WalkiePrinterOk = walkiePrinterOk,
                WalkiePrinterNote = walkiePrinterOk ? "" : "Ghi nhận lỗi Bộ đàm / Máy in QR khi nhận máy đầu ca",
                CompletedTurns = todayCompleted.Count,
                ActiveVehiclesCount = activeCount,
                OpenIncidentsCount = openInc,
                CreatedAt = nowUtc
            };

            if (reportIncidentToManager)
            {
                ho.Status = "DISPUTED";
                ho.DisputedBy = actorName;
                ho.DisputeReason = $"[Ca trước quên bàn giao] {cleanNotes}";
                ho.DisputedAt = nowUtc;
                ho.Notes = $"NV {actorName} kiểm đếm quỹ lẻ thực tế: {ho.PettyCashHandover:N0}đ • Báo Quản lý ca xử lý trước khi mở {matchedShift.ShiftLabel}.";
                _shiftHandovers.Insert(0, ho);

                var mgrUser = _users.FirstOrDefault(u => u.Role == "MANAGER");
                _incidents.Insert(0, new IncidentReport
                {
                    Id = ++_nextIncidentId,
                    SlotCode = "TRAM-CONG",
                    ZoneCode = "ZONE-NT",
                    Title = $"[KHẨN] Ca trước quên bàn giao — {actorName} báo sự cố đầu {matchedShift.ShiftLabel}: {cleanNotes}",
                    Severity = "HIGH",
                    Status = "OPEN",
                    AssignedTo = mgrUser?.FullName ?? "Võ Việt Thắng",
                    AssignedUsername = mgrUser?.Username ?? "manager",
                    AssignedRole = "MANAGER",
                    CreatedAt = nowUtc
                });

                RecordAudit(actorName, "GATE_STAFF", "HANDOVER", "Báo Quản lý ca (Ca trước quên bàn giao)", code, $"Quỹ lẻ thực tế: {ho.PettyCashHandover:N0}đ • Lý do: {cleanNotes}");
                return (true, $"Đã ghi nhận cảnh báo ({code}) và chuyển trạng thái chờ Quản lý ca can thiệp trước khi mở {matchedShift.ShiftLabel}.", ho);
            }

            ho.Status = "ACKNOWLEDGED";
            ho.AcknowledgedBy = actorName;
            ho.AcknowledgedAt = nowUtc;
            ho.Notes = string.IsNullOrWhiteSpace(cleanNotes)
                ? $"Mở {matchedShift.ShiftLabel} khi ca trước chưa bàn giao • Quỹ lẻ đầu ca tự kiểm đếm: {ho.PettyCashHandover:N0}đ."
                : $"Mở {matchedShift.ShiftLabel} khi ca trước chưa bàn giao • Quỹ lẻ: {ho.PettyCashHandover:N0}đ • Ghi chú: {cleanNotes}";
            _shiftHandovers.Insert(0, ho);

            matchedShift.Status = "ON_DUTY";
            matchedShift.UpdatedAt = nowUtc;

            // Tự động ghi nhận 1 phiếu cảnh báo cho Quản lý ca biết ca trước đã quên chốt ca
            var managerUser = _users.FirstOrDefault(u => u.Role == "MANAGER");
            _incidents.Insert(0, new IncidentReport
            {
                Id = ++_nextIncidentId,
                SlotCode = "TRAM-CONG",
                ZoneCode = "ZONE-NT",
                Title = $"Cảnh báo quên bàn giao: {prevLabel} — {actorName} đã tự kiểm đếm quỹ lẻ ({ho.PettyCashHandover:N0}đ) và mở {matchedShift.ShiftLabel}",
                Severity = "MEDIUM",
                Status = "OPEN",
                AssignedTo = managerUser?.FullName ?? "Võ Việt Thắng",
                AssignedUsername = managerUser?.Username ?? "manager",
                AssignedRole = "MANAGER",
                CreatedAt = nowUtc
            });

            RecordAudit(actorName, "GATE_STAFF", "HANDOVER", "Mở ca (Ca trước chưa bàn giao)", code, $"Mở {matchedShift.ShiftLabel} • Tự kiểm đếm quỹ lẻ: {ho.PettyCashHandover:N0}đ • Đã báo Quản lý ca");
            return (true, $"Đã ghi nhận ca trước chưa bàn giao, tự kiểm đếm đầu ca ({ho.PettyCashHandover:N0}đ) & mở {matchedShift.ShiftLabel} thành công!", ho);
        }
    }

    // =========================================================================
    // QUẢN LÝ CA: Phân ca làm & Phân công khu vực trực cho Nhân sự bãi xe
    // =========================================================================
    private static string GetShiftLabel(string shiftType) => shiftType switch
    {
        "AFTERNOON" => "Ca Chiều (14:00 - 22:00)",
        "NIGHT" => "Ca Đêm (22:00 - 06:00)",
        _ => "Ca Sáng (06:00 - 14:00)"
    };

    private static string GetAreaLabel(string areaCode) => areaCode switch
    {
        "ZONE-EV" => "Zone EV & 12 Trụ sạc VinFast",
        "ZONE-NT-TH" => "Zone NT (Ngoài trời) & Hầm B1 (TH)",
        "ZONE-VIP" => "Khu VIP Mái che",
        "ALL" => "Điều hành & Giám sát Toàn bãi",
        _ => "Trạm Kiểm soát Cổng Vào/Ra"
    };

    public (bool Ok, string Message, StaffShiftAssignment? Assignment) UpsertShiftAssignment(
        long? id, string staffUsername, string shiftType, string assignedArea, string status, string? notes, string? actorName = null)
    {
        lock (_lock)
        {
            var actor = string.IsNullOrWhiteSpace(actorName) ? "Võ Việt Thắng" : actorName.Trim();
            var user = _users.FirstOrDefault(u => u.Username.Equals((staffUsername ?? "").Trim(), StringComparison.OrdinalIgnoreCase));
            if (user is null) return (false, "Không tìm thấy nhân sự được chọn trong danh sách tài khoản.", null);
            if (user.Role is "CUSTOMER" or "ADMIN")
                return (false, $"Không thể phân ca trực bãi xe cho tài khoản vai trò {user.Role}.", null);

            var cleanShift = (shiftType ?? "MORNING").Trim().ToUpperInvariant();
            if (cleanShift is not ("MORNING" or "AFTERNOON" or "NIGHT")) cleanShift = "MORNING";

            var cleanArea = (assignedArea ?? "GATE").Trim().ToUpperInvariant();
            if (cleanArea is not ("GATE" or "ZONE-EV" or "ZONE-NT-TH" or "ZONE-VIP" or "ALL")) cleanArea = "GATE";

            var cleanStatus = (status ?? "ON_DUTY").Trim().ToUpperInvariant();
            if (cleanStatus is not ("ON_DUTY" or "STANDBY" or "OFF")) cleanStatus = "ON_DUTY";

            StaffShiftAssignment? item = id.HasValue ? _shiftAssignments.FirstOrDefault(s => s.Id == id.Value) : null;
            // Chống trùng lịch: nếu nhân sự đã có dòng phân ca cho cùng khung ca -> cập nhật tại chỗ thay vì nhân bản
            item ??= _shiftAssignments.FirstOrDefault(s =>
                s.StaffUsername.Equals(user.Username, StringComparison.OrdinalIgnoreCase) &&
                s.ShiftType.Equals(cleanShift, StringComparison.OrdinalIgnoreCase));
            if (item is null)
            {
                item = new StaffShiftAssignment { Id = ++_nextShiftAssignmentId };
                _shiftAssignments.Insert(0, item);
            }

            item.StaffUsername = user.Username;
            item.StaffName = user.FullName;
            item.StaffRole = user.Role;
            item.ShiftType = cleanShift;
            item.ShiftLabel = GetShiftLabel(cleanShift);
            item.AssignedArea = cleanArea;
            item.AreaLabel = GetAreaLabel(cleanArea);
            item.Status = cleanStatus;
            item.Notes = (notes ?? "").Trim();
            item.UpdatedAt = DateTimeOffset.UtcNow;

            RecordAudit(actor, "MANAGER", "SHIFT", "Phân ca nhân sự", item.StaffName, $"{item.ShiftLabel} • Khu vực: {item.AreaLabel} • Trạng thái: {item.Status}");
            return (true, $"Đã phân ca {item.ShiftLabel} tại {item.AreaLabel} cho {item.StaffName}.", item);
        }
    }

    public (bool Ok, string Message) DeleteShiftAssignment(long id)
    {
        lock (_lock)
        {
            var item = _shiftAssignments.FirstOrDefault(s => s.Id == id);
            if (item is null) return (false, "Không tìm thấy lịch phân ca cần xóa.");
            _shiftAssignments.Remove(item);
            RecordAudit("Võ Việt Thắng", "MANAGER", "SHIFT", "Xóa lịch phân ca", item.StaffName, $"Gỡ khỏi {item.ShiftLabel} • {item.AreaLabel}");
            return (true, $"Đã xóa lịch trực của {item.StaffName} ({item.ShiftLabel}).");
        }
    }

    // =========================================================================
    // SPRINT 4: US36 Mô phỏng Nhận diện Biển số tự động (ALPR) tại Cổng
    // =========================================================================
    public (bool Ok, string DetectedPlate, string StatusType, string TargetTab, string Message, string? TokenOrCode, string? SlotCode) LookupPlateAlpr(string rawPlateOrFilename)
    {
        lock (_lock)
        {
            var raw = (rawPlateOrFilename ?? "").Trim().ToUpperInvariant();
            // Trích xuất mẫu biển số Việt Nam (VD: 51K-888.99, 59X3-678.90, 30H-123.45)
            var match = System.Text.RegularExpressions.Regex.Match(raw, @"\d{2}[A-Z][A-Z0-9]?[-.\s]?\d{3,5}(?:\.\d{2})?");
            var plate = match.Success ? match.Value.Replace(" ", "-") : raw;
            if (string.IsNullOrWhiteSpace(plate) || plate.Length < 5)
                return (false, "", "INVALID", "walkin", "Không nhận diện được định dạng biển số xe hợp lệ từ ảnh/chuỗi đầu vào.", null, null);

            // 1. Đang có phiên đỗ ACTIVE -> chuyển thẳng Check-out
            var activeSess = _sessions.FirstOrDefault(s => s.Status == "ACTIVE" && s.LicensePlate.Equals(plate, StringComparison.OrdinalIgnoreCase));
            if (activeSess is not null)
                return (true, activeSess.LicensePlate, "ACTIVE_SESSION", "checkout", $"ALPR nhận diện xe {activeSess.LicensePlate} đang đỗ tại ô {activeSess.SlotCode} → Tự động mở bảng tính phí Check-out.", activeSess.QrToken, activeSess.SlotCode);

            // 2. Có lịch đặt trước RESERVED -> chuyển Check-in đặt trước
            var reservedBk = _bookings.FirstOrDefault(b => b.Status == "RESERVED" && b.LicensePlate.Equals(plate, StringComparison.OrdinalIgnoreCase));
            if (reservedBk is not null)
                return (true, reservedBk.LicensePlate, "RESERVED_BOOKING", "checkin-qr", $"ALPR nhận diện xe {reservedBk.LicensePlate} đã đặt chỗ trước tại ô {reservedBk.SlotCode} (Vé {reservedBk.BookingCode}).", reservedBk.BookingCode, reservedBk.SlotCode);

            // 3. Có gói vé tháng cố định -> chuyển Check-in Vé tháng (QR Ticketless)
            var pass = _monthlyPasses.FirstOrDefault(m => m.Status == "ACTIVE" && m.LicensePlate.Equals(plate, StringComparison.OrdinalIgnoreCase));
            if (pass is not null)
                return (true, pass.LicensePlate, "MONTHLY_PASS", "checkin-qr",
                    $"ALPR nhận diện xe VÉ THÁNG {pass.LicensePlate} — Ô cố định {pass.SlotCode} (Mã {pass.PassCode}). Sẵn sàng mở barie vào bãi (Phí đỗ: 0đ)!",
                    pass.PassCode, pass.SlotCode);

            // 4. Xe vãng lai mới -> tự điền form tiếp nhận vãng lai
            return (true, plate, "WALK_IN", "walkin", $"ALPR nhận diện xe vãng lai mới: {plate}. Đã tự động điền biển số vào form Tiếp nhận xe vào.", null, null);
        }
    }

    // =========================================================================
    // SPRINT 4: US37 Quản lý & Áp dụng Mã Ưu đãi / Voucher
    // =========================================================================
    public (bool Ok, string Message, Voucher? Voucher) CreateVoucher(string code, string title, int discountPercent, string applicableTarget, int validDays)
    {
        lock (_lock)
        {
            var clean = (code ?? "").Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(clean) || clean.Length < 4)
                return (false, "Mã Voucher phải có ít nhất 4 ký tự (VD: VINFAST20).", null);
            if (_vouchers.Any(v => v.Code.Equals(clean, StringComparison.OrdinalIgnoreCase)))
                return (false, $"Mã ưu đãi \"{clean}\" đã tồn tại.", null);

            int pct = Math.Clamp(discountPercent, 5, 50);
            var target = (applicableTarget ?? "ALL").Trim().ToUpperInvariant();
            if (target is not ("ALL" or "EV" or "MONTHLY_PASS")) target = "ALL";

            var v = new Voucher
            {
                Id = ++_nextVoucherId,
                Code = clean,
                Title = string.IsNullOrWhiteSpace(title) ? $"Ưu đãi giảm {pct}%" : title.Trim(),
                DiscountPercent = pct,
                ApplicableTarget = target,
                IsActive = true,
                ExpiryDate = DateTimeOffset.UtcNow.AddDays(Math.Clamp(validDays <= 0 ? 60 : validDays, 1, 365)),
                UsageCount = 0
            };
            _vouchers.Insert(0, v);
            RecordAudit("Nguyễn Phước Sang", "ADMIN", "PRICING", "Tạo mã ưu đãi Voucher", v.Code, $"Giảm {v.DiscountPercent}% • Phạm vi: {v.ApplicableTarget}");
            return (true, $"Đã tạo mã ưu đãi {v.Code} (Giảm {v.DiscountPercent}%).", v);
        }
    }

    public (bool Ok, string Message, Voucher? Voucher) ToggleVoucher(long id)
    {
        lock (_lock)
        {
            var v = _vouchers.FirstOrDefault(x => x.Id == id);
            if (v is null) return (false, "Không tìm thấy mã ưu đãi.", null);
            v.IsActive = !v.IsActive;
            RecordAudit("Nguyễn Phước Sang", "ADMIN", "PRICING", v.IsActive ? "Kích hoạt Voucher" : "Tạm ngưng Voucher", v.Code, v.Title);
            return (true, $"Đã {(v.IsActive ? "kích hoạt" : "tạm ngưng")} mã ưu đãi {v.Code}.", v);
        }
    }

    public (bool Ok, string Message, Voucher? Voucher) ValidateVoucher(string code, string? zoneCode)
    {
        lock (_lock)
        {
            var clean = (code ?? "").Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(clean)) return (false, "Vui lòng nhập mã ưu đãi.", null);
            var v = _vouchers.FirstOrDefault(x => x.Code.Equals(clean, StringComparison.OrdinalIgnoreCase));
            if (v is null) return (false, $"Mã ưu đãi \"{clean}\" không tồn tại.", null);
            if (!v.IsActive) return (false, $"Mã ưu đãi \"{clean}\" hiện đã tạm ngưng áp dụng.", null);
            if (v.ExpiryDate < DateTimeOffset.UtcNow) return (false, $"Mã ưu đãi \"{clean}\" đã hết hạn.", null);
            if (v.ApplicableTarget == "EV" && !(zoneCode ?? "").Contains("EV", StringComparison.OrdinalIgnoreCase))
                return (false, $"Mã \"{clean}\" chỉ áp dụng cho phân khu Xe Điện (Zone EV).", null);
            return (true, $"Áp dụng thành công mã {v.Code}: Giảm thêm {v.DiscountPercent}%!", v);
        }
    }

    // =========================================================================
    // SPRINT 4: US38 Tự động giải phóng ô đặt trước Quá hạn (No-show > 30 phút)
    // =========================================================================
    public (bool Ok, string Message, int ReleasedCount) ReleaseNoShowBookings(string? actorName)
    {
        lock (_lock)
        {
            var threshold = DateTimeOffset.UtcNow.AddMinutes(-30);
            var expired = _bookings.Where(b => b.Status == "RESERVED" && b.StartTime < threshold).ToList();
            if (expired.Count == 0)
                return (true, "Hiện không có lịch đặt trước nào quá hạn 30 phút chưa Check-in.", 0);

            var releasedSlots = new List<string>();
            foreach (var bk in expired)
            {
                bk.Status = "CANCELLED";
                var slot = _slots.FirstOrDefault(s => s.SlotCode.Equals(bk.SlotCode, StringComparison.OrdinalIgnoreCase));
                if (slot is not null && slot.Status == "RESERVED" &&
                    !_monthlyPasses.Any(m => m.Status == "ACTIVE" && m.SlotCode.Equals(slot.SlotCode, StringComparison.OrdinalIgnoreCase)))
                {
                    slot.Status = "AVAILABLE";
                    slot.CurrentPlate = null;
                    slot.UpdatedAt = DateTimeOffset.UtcNow;
                }
                releasedSlots.Add(bk.SlotCode);
            }

            RecordAudit(string.IsNullOrWhiteSpace(actorName) ? "Võ Việt Thắng" : actorName, "MANAGER", "BOOKING", "Hủy giữ chỗ quá giờ chưa đến (>30p)", string.Join(", ", releasedSlots), $"Hủy tự động {expired.Count} đơn đặt trước quá 30 phút chưa Check-in");
            return (true, $"Đã tự động giải phóng {expired.Count} ô quá hạn chưa Check-in: {string.Join(", ", releasedSlots)}.", expired.Count);
        }
    }

    private static List<ParkingZone> BuildInitialZones() =>
    [
        new() { Id = 1, ZoneCode = "ZONE-EV", ZoneName = "Zone EV — Khu Chuyên biệt Xe Điện (Trụ sạc VinFast)", VehicleType = "CAR", HourlyRate = 20000, OvernightRate = 140000, Capacity = 37, IsActive = true, Description = "37 chỗ (12 Ô tô điện EV-O01..O12 & 25 Xe máy điện EV-X01..X25) • 12 Trụ sạc VinFast 4.500đ/kWh • Vách ngăn PCCC" },
        new() { Id = 2, ZoneCode = "ZONE-NT", ZoneName = "Zone NT — Khu Ngoài Trời (Ô tô & Xe máy xăng)", VehicleType = "CAR", HourlyRate = 15000, OvernightRate = 100000, Capacity = 65, IsActive = true, Description = "65 chỗ (20 Ô tô xăng NT-O01..O20 & 45 Xe máy xăng NT-X01..X45) • Bãi mặt đất thoáng rộng sát lối ra chính" },
        new() { Id = 3, ZoneCode = "ZONE-TH", ZoneName = "Zone TH — Tầng Hầm B1 (Chỉ nhận xe xăng - PCCC)", VehicleType = "CAR", HourlyRate = 20000, OvernightRate = 130000, Capacity = 40, IsActive = true, Description = "40 chỗ (10 Ô tô xăng TH-O01..O10 & 30 Xe máy xăng TH-X01..X30) • Quy định an toàn PCCC không nhận xe điện" },
        new() { Id = 4, ZoneCode = "ZONE-VIP", ZoneName = "Zone VIP — Khu VIP Mái Che (Sát cổng chính)", VehicleType = "CAR", HourlyRate = 30000, OvernightRate = 180000, Capacity = 8, IsActive = true, Description = "8 chỗ Ô tô xăng (VIP-O01..O08) • Có mái che riêng sát cổng kiểm soát, ưu tiên đặt lịch trước" }
    ];

    private static List<ParkingSlot> BuildInitial150Slots()
    {
        var list = new List<ParkingSlot>(150);
        long id = 1;

        // 150 ô đỗ vật lý cố định (100% AVAILABLE — không tạo xe/lịch giả; mọi trạng thái phát sinh từ thao tác thật)
        void AddGroup(long zoneId, string zonePrefix, string typePrefix, int count, string dbVehicleType)
        {
            for (int i = 1; i <= count; i++)
            {
                list.Add(new ParkingSlot
                {
                    Id = id++,
                    ZoneId = zoneId,
                    SlotCode = $"{zonePrefix}-{typePrefix}{i:D2}",
                    VehicleType = dbVehicleType,
                    Status = "AVAILABLE",
                    CurrentPlate = null,
                    UpdatedAt = DateTimeOffset.UtcNow
                });
            }
        }

        AddGroup(1, "EV", "O", 12, "CAR");
        AddGroup(1, "EV", "X", 25, "MOTORBIKE");
        AddGroup(2, "NT", "O", 20, "CAR");
        AddGroup(2, "NT", "X", 45, "MOTORBIKE");
        AddGroup(3, "TH", "O", 10, "CAR");
        AddGroup(3, "TH", "X", 30, "MOTORBIKE");
        AddGroup(4, "VIP", "O", 8, "CAR");

        return list;
    }

    // Dữ liệu vận hành bắt đầu trống 100% — chỉ ghi nhận dữ liệu phát sinh thật
    private static List<Vehicle> BuildInitialVehicles() => [];
    private static List<Booking> BuildInitialBookings(List<ParkingSlot> _) => [];
    private static List<ParkingSession> BuildInitialSessions() => [];

    private static List<User> BuildInitialUsers() =>
    [
        new() { Id = 1, Username = "admin", PasswordHash = "123456", FullName = "Nguyễn Phước Sang", Phone = "0901234567", Email = "sang.admin@smartpark.vn", Role = "ADMIN", Status = "ACTIVE" },
        new() { Id = 2, Username = "manager", PasswordHash = "123456", FullName = "Võ Việt Thắng", Phone = "0912345678", Email = "thang.manager@smartpark.vn", Role = "MANAGER", Status = "ACTIVE" },
        new() { Id = 3, Username = "gate_staff", PasswordHash = "123456", FullName = "Đoàn Tiến Đạt", Phone = "0987654321", Email = "dat.gate@smartpark.vn", Role = "GATE_STAFF", Status = "ACTIVE" },
        new() { Id = 4, Username = "accountant", PasswordHash = "123456", FullName = "Lê Thị Thu Ngân", Phone = "0904567890", Email = "ngan.acc@smartpark.vn", Role = "ACCOUNTANT", Status = "ACTIVE" },
        new() { Id = 5, Username = "technician", PasswordHash = "123456", FullName = "Trần Kỹ Thuật", Phone = "0905678901", Email = "kythuat.ev@smartpark.vn", Role = "TECHNICIAN", Status = "ACTIVE" },
        new() { Id = 6, Username = "customer", PasswordHash = "123456", FullName = "Phạm Minh Khách", Phone = "0906789012", Email = "minhkhach@smartpark.vn", Role = "CUSTOMER", Status = "ACTIVE" },
        new() { Id = 7, Username = "gate_ca2", PasswordHash = "123456", FullName = "Nguyễn Minh Hiếu", Phone = "0988112233", Email = "hieu.gate@smartpark.vn", Role = "GATE_STAFF", Status = "ACTIVE" },
        new() { Id = 8, Username = "gate_ca3", PasswordHash = "123456", FullName = "Trần Quốc Bảo", Phone = "0988223344", Email = "bao.gate@smartpark.vn", Role = "GATE_STAFF", Status = "ACTIVE" },
        new() { Id = 9, Username = "tech_ca2", PasswordHash = "123456", FullName = "Lê Văn Bảo", Phone = "0905112233", Email = "bao.tech@smartpark.vn", Role = "TECHNICIAN", Status = "ACTIVE" },
        new() { Id = 10, Username = "tech_ca3", PasswordHash = "123456", FullName = "Đỗ Hoàng Phúc", Phone = "0905223344", Email = "phuc.tech@smartpark.vn", Role = "TECHNICIAN", Status = "ACTIVE" },
        new() { Id = 11, Username = "manager_ca2", PasswordHash = "123456", FullName = "Phạm Quốc Hùng", Phone = "0912889900", Email = "hung.manager@smartpark.vn", Role = "MANAGER", Status = "ACTIVE" }
    ];

    private static List<MonthlyPass> BuildInitialMonthlyPasses() => [];

    // 12 trụ sạc VinFast EV cố định gắn EV-O01..EV-O12 (100% ONLINE sẵn sàng đón xe điện thật)
    private static List<EvCharger> BuildInitial12Chargers(List<ParkingSlot> _)
    {
        var list = new List<EvCharger>(12);
        for (int i = 1; i <= 12; i++)
        {
            list.Add(new EvCharger
            {
                Id = i,
                ChargerCode = $"VF-CH{i:D2}",
                SlotCode = $"EV-O{i:D2}",
                PowerKw = i <= 4 ? 60 : (i <= 8 ? 22 : 11),
                Status = "ONLINE",
                CurrentPlate = null,
                Notes = "Hoạt động ổn định — Sẵn sàng đón xe điện",
                LastChecked = DateTimeOffset.UtcNow
            });
        }
        return list;
    }

    // Toàn bộ dữ liệu vận hành (Sự cố, Nhật ký, Bàn giao ca, Biên bản PCCC, Ảnh nghiệm thu) để trống 100%
    private static List<IncidentReport> BuildInitialIncidents() => [];
    private static List<AuditLog> BuildInitialAuditLogs() => [];
    private static List<ShiftHandover> BuildInitialShiftHandovers() => [];

    // Dữ liệu gốc cố định: Lịch phân ca 3 ca chuẩn (Tất cả NV trực cổng ở STANDBY sẵn sàng mở đúng ca của mình)
    private static List<StaffShiftAssignment> BuildInitialShiftAssignments() =>
    [
        new() { Id = 1, StaffUsername = "gate_staff", StaffName = "Đoàn Tiến Đạt", StaffRole = "GATE_STAFF", ShiftType = "MORNING", ShiftLabel = "Ca Sáng (06:00 - 14:00)", AssignedArea = "GATE", AreaLabel = "Trạm Kiểm soát Cổng Vào/Ra", Status = "STANDBY", Notes = "Trực cổng Ca Sáng (06:00 - 14:00)" },
        new() { Id = 2, StaffUsername = "technician", StaffName = "Trần Kỹ Thuật", StaffRole = "TECHNICIAN", ShiftType = "MORNING", ShiftLabel = "Ca Sáng (06:00 - 14:00)", AssignedArea = "ZONE-EV", AreaLabel = "Zone EV & 12 Trụ sạc VinFast", Status = "ON_DUTY", Notes = "Kỹ thuật trụ sạc EV & an toàn PCCC Hầm B1" },
        new() { Id = 3, StaffUsername = "manager", StaffName = "Võ Việt Thắng", StaffRole = "MANAGER", ShiftType = "MORNING", ShiftLabel = "Ca Sáng (06:00 - 14:00)", AssignedArea = "ALL", AreaLabel = "Điều hành & Giám sát Toàn bãi", Status = "ON_DUTY", Notes = "Điều hành chung 4 khu EV, NT, TH, VIP" },
        new() { Id = 4, StaffUsername = "gate_ca2", StaffName = "Nguyễn Minh Hiếu", StaffRole = "GATE_STAFF", ShiftType = "AFTERNOON", ShiftLabel = "Ca Chiều (14:00 - 22:00)", AssignedArea = "GATE", AreaLabel = "Trạm Kiểm soát Cổng Vào/Ra", Status = "STANDBY", Notes = "Trực cổng Ca Chiều (14:00 - 22:00)" },
        new() { Id = 5, StaffUsername = "tech_ca2", StaffName = "Lê Văn Bảo", StaffRole = "TECHNICIAN", ShiftType = "AFTERNOON", ShiftLabel = "Ca Chiều (14:00 - 22:00)", AssignedArea = "ZONE-NT-TH", AreaLabel = "Zone NT (Ngoài trời) & Hầm B1 (TH)", Status = "ON_DUTY", Notes = "Tuần tra tầng hầm B1 & bảo trì thiết bị cổng" },
        new() { Id = 6, StaffUsername = "manager_ca2", StaffName = "Phạm Quốc Hùng", StaffRole = "MANAGER", ShiftType = "AFTERNOON", ShiftLabel = "Ca Chiều (14:00 - 22:00)", AssignedArea = "ALL", AreaLabel = "Điều hành & Giám sát Toàn bãi", Status = "ON_DUTY", Notes = "Quản lý ca chiều & hỗ trợ giám sát từ xa ca đêm" },
        new() { Id = 7, StaffUsername = "gate_ca3", StaffName = "Trần Quốc Bảo", StaffRole = "GATE_STAFF", ShiftType = "NIGHT", ShiftLabel = "Ca Đêm (22:00 - 06:00)", AssignedArea = "GATE", AreaLabel = "Trạm Kiểm soát Cổng Vào/Ra", Status = "STANDBY", Notes = "Trực cổng Ca Đêm (22:00 - 06:00)" },
        new() { Id = 8, StaffUsername = "tech_ca3", StaffName = "Đỗ Hoàng Phúc", StaffRole = "TECHNICIAN", ShiftType = "NIGHT", ShiftLabel = "Ca Đêm (22:00 - 06:00)", AssignedArea = "ZONE-EV", AreaLabel = "Zone EV & 12 Trụ sạc VinFast", Status = "STANDBY", Notes = "Giám sát sạc điện qua đêm & an toàn PCCC Hầm B1" }
    ];

    // Dữ liệu gốc cố định: 2 mã ưu đãi cấu hình sẵn (chưa có lượt sử dụng giả)
    private static List<Voucher> BuildInitialVouchers() =>
    [
        new() { Id = 1, Code = "VINFAST20", Title = "Ưu đãi 20% dành riêng cho Khu Xe Điện Zone EV", DiscountPercent = 20, ApplicableTarget = "EV", IsActive = true, ExpiryDate = DateTimeOffset.UtcNow.AddDays(60), UsageCount = 0 },
        new() { Id = 2, Code = "SMARTPARK10", Title = "Giảm thêm 10% cho mọi khách đăng ký Gói vé tháng", DiscountPercent = 10, ApplicableTarget = "ALL", IsActive = true, ExpiryDate = DateTimeOffset.UtcNow.AddDays(90), UsageCount = 0 }
    ];

    private static List<PcccInspectionReport> BuildInitialPcccReports() => [];
    private static List<MaintenanceProof> BuildInitialMaintenanceProofs() => [];
}
