using System.Data;

namespace VictoryHotelManagementSystem.Models
{
    public class DashboardStats
    {
        public int TotalRooms { get; set; }
        public int AvailableRooms { get; set; }
        public int OccupiedRooms { get; set; }
        public int ReservedRooms { get; set; }
        public int MaintenanceRooms { get; set; }
        public int TotalGuests { get; set; }
        public int TodayCheckIns { get; set; }
        public int TodayCheckOuts { get; set; }
        public int ActiveReservations { get; set; }
        public decimal TodayRevenue { get; set; }
        public decimal MonthlyRevenue { get; set; }
    }

    public class DailyRevenue
    {
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
    }

    public class DashboardData
    {
        public DashboardStats Stats { get; set; } = new();
        public List<DailyRevenue> Last7Days { get; set; } = new();
        public DataTable RecentReservations { get; set; } = new();
        public DataTable RecentTransactions { get; set; } = new();
        public DataTable UpcomingCheckOuts { get; set; } = new();
    }
}
