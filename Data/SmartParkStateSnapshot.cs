using SmartParking_management.Models;

namespace SmartParking_management.Data;

public class SmartParkStateSnapshot
{
    public long Version { get; set; } = 1;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<ParkingZone> Zones { get; set; } = [];
    public List<ParkingSlot> Slots { get; set; } = [];
    public List<Vehicle> Vehicles { get; set; } = [];
    public List<Booking> Bookings { get; set; } = [];
    public List<ParkingSession> Sessions { get; set; } = [];
    public List<User> Users { get; set; } = [];
    public List<MonthlyPass> MonthlyPasses { get; set; } = [];
    public List<EvCharger> Chargers { get; set; } = [];
    public List<IncidentReport> Incidents { get; set; } = [];
    public List<AuditLog> AuditLogs { get; set; } = [];
    public List<ShiftHandover> ShiftHandovers { get; set; } = [];
    public List<StaffShiftAssignment> ShiftAssignments { get; set; } = [];
    public List<Voucher> Vouchers { get; set; } = [];
    public List<PcccInspectionReport> PcccReports { get; set; } = [];
    public List<MaintenanceProof> MaintenanceProofs { get; set; } = [];
    public PricingConfig Pricing { get; set; } = new();
}
