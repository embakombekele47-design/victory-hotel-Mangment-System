using System.Data;

namespace VictoryHotelManagementSystem.Models
{
    public enum ReportKind
    {
        DailyRevenue, WeeklyRevenue, MonthlyRevenue, YearlyRevenue,
        RoomOccupancy, AvailableRooms, Reservations, GuestHistory,
        CheckIns, CheckOuts, Payments, UnpaidBills, Employees
    }

    /// <summary>The date range that is filled in when a report is chosen.</summary>
    public enum DatePreset { Today, Last7Days, ThisMonth, ThisYear }

    public class ReportDefinition
    {
        public ReportKind Kind { get; }
        public string Name { get; }
        public string Description { get; }
        public DatePreset Preset { get; }

        public ReportDefinition(ReportKind kind, string name, string description, DatePreset preset)
        {
            Kind = kind;
            Name = name;
            Description = description;
            Preset = preset;
        }

        public override string ToString() => Name;
    }

    public class ReportResult
    {
        public string Title { get; set; } = "";
        public string Period { get; set; } = "";
        public DataTable Table { get; set; } = new();
        public List<string> Summary { get; set; } = new();
        public DateTime GeneratedAt { get; set; } = DateTime.Now;
        public string GeneratedBy { get; set; } = "";
    }
}