using System.Data;
using Microsoft.Data.SqlClient;
using VictoryHotelManagementSystem.Models;

namespace VictoryHotelManagementSystem.DataAccess
{
    /// <summary>All SQL for the dashboard. Read-only, parameterized queries.</summary>
    public class DashboardRepository
    {
        public DashboardData Load(bool includeFinance)
        {
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();

            var data = new DashboardData
            {
                Stats = ReadStats(conn, includeFinance),
                RecentReservations = FillTable(conn, RecentReservationsSql),
                UpcomingCheckOuts = FillTable(conn, UpcomingCheckOutsSql)
            };

            if (includeFinance)
            {
                data.Last7Days = ReadLast7Days(conn);
                data.RecentTransactions = FillTable(conn, RecentTransactionsSql);
            }
            else
            {
                data.Last7Days = BuildEmptyWeek();
            }

            return data;
        }

        // ------------------------------------------------------------------
        private const string StatsSql = @"
            DECLARE @today DATE = CAST(GETDATE() AS DATE);
            DECLARE @monthStart DATE = DATEFROMPARTS(YEAR(@today), MONTH(@today), 1);

            SELECT
              (SELECT COUNT(*) FROM dbo.Room) AS TotalRooms,
              (SELECT COUNT(*) FROM dbo.Room WHERE Room_Status = N'Occupied') AS Occupied,
              (SELECT COUNT(*) FROM dbo.Room WHERE Room_Status = N'Maintenance') AS Maintenance,
              (SELECT COUNT(DISTINCT r.Room_ID)
                 FROM dbo.Reservation r
                 JOIN dbo.Room rm ON rm.Room_ID = r.Room_ID
                WHERE r.Reservation_Status IN (N'Pending', N'Confirmed')
                  AND r.Check_In_Date <= @today AND r.Check_Out_Date > @today
                  AND rm.Room_Status = N'Available') AS Reserved,
              (SELECT COUNT(*) FROM dbo.Guest) AS Guests,
              (SELECT COUNT(*) FROM dbo.CheckInCheckOut WHERE CAST(Check_In_Time AS DATE) = @today) AS CheckIns,
              (SELECT COUNT(*) FROM dbo.CheckInCheckOut WHERE CAST(Check_Out_Time AS DATE) = @today) AS CheckOuts,
              (SELECT COUNT(*) FROM dbo.Reservation
                WHERE Reservation_Status IN (N'Pending', N'Confirmed', N'Checked-In')) AS ActiveRes,
              CASE WHEN @Finance = 1 THEN
                (SELECT ISNULL(SUM(Amount), 0) FROM dbo.Payments WHERE CAST(Payment_Date AS DATE) = @today)
              ELSE 0 END AS TodayRev,
              CASE WHEN @Finance = 1 THEN
                (SELECT ISNULL(SUM(Amount), 0) FROM dbo.Payments
                  WHERE Payment_Date >= @monthStart AND Payment_Date < DATEADD(MONTH, 1, @monthStart))
              ELSE 0 END AS MonthRev;";

        private static DashboardStats ReadStats(SqlConnection conn, bool includeFinance)
        {
            using var cmd = new SqlCommand(StatsSql, conn);
            cmd.Parameters.Add("@Finance", SqlDbType.Bit).Value = includeFinance;

            using SqlDataReader r = cmd.ExecuteReader();
            r.Read();

            var s = new DashboardStats
            {
                TotalRooms = Convert.ToInt32(r["TotalRooms"]),
                OccupiedRooms = Convert.ToInt32(r["Occupied"]),
                MaintenanceRooms = Convert.ToInt32(r["Maintenance"]),
                ReservedRooms = Convert.ToInt32(r["Reserved"]),
                TotalGuests = Convert.ToInt32(r["Guests"]),
                TodayCheckIns = Convert.ToInt32(r["CheckIns"]),
                TodayCheckOuts = Convert.ToInt32(r["CheckOuts"]),
                ActiveReservations = Convert.ToInt32(r["ActiveRes"]),
                TodayRevenue = Convert.ToDecimal(r["TodayRev"]),
                MonthlyRevenue = Convert.ToDecimal(r["MonthRev"])
            };

            s.AvailableRooms = Math.Max(0,
                s.TotalRooms - s.OccupiedRooms - s.MaintenanceRooms - s.ReservedRooms);
            return s;
        }

        // ------------------------------------------------------------------
        private static List<DailyRevenue> ReadLast7Days(SqlConnection conn)
        {
            const string sql = @"
                SELECT CAST(Payment_Date AS DATE) AS D, SUM(Amount) AS Total
                FROM dbo.Payments
                WHERE Payment_Date >= @From
                GROUP BY CAST(Payment_Date AS DATE);";

            DateTime from = DateTime.Today.AddDays(-6);
            var totals = new Dictionary<DateTime, decimal>();

            using (var cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@From", SqlDbType.DateTime2).Value = from;
                using SqlDataReader r = cmd.ExecuteReader();
                while (r.Read())
                    totals[r.GetDateTime(0).Date] = Convert.ToDecimal(r["Total"]);
            }

            var list = new List<DailyRevenue>();
            for (int i = 0; i < 7; i++)
            {
                DateTime day = from.AddDays(i);
                list.Add(new DailyRevenue { Date = day, Amount = totals.TryGetValue(day, out decimal v) ? v : 0m });
            }
            return list;
        }

        private static List<DailyRevenue> BuildEmptyWeek()
        {
            var list = new List<DailyRevenue>();
            for (int i = 6; i >= 0; i--)
                list.Add(new DailyRevenue { Date = DateTime.Today.AddDays(-i), Amount = 0m });
            return list;
        }

        // ------------------------------------------------------------------
        private const string RecentReservationsSql = @"
            SELECT TOP 8
                   r.Reservation_ID AS [ID],
                   g.Full_Name AS [Guest],
                   rm.Room_Number AS [Room],
                   CONVERT(VARCHAR(10), r.Check_In_Date, 23)  AS [Check-in],
                   CONVERT(VARCHAR(10), r.Check_Out_Date, 23) AS [Check-out],
                   r.Reservation_Status AS [Status]
            FROM dbo.Reservation r
            JOIN dbo.Guest g  ON g.Guest_ID = r.Guest_ID
            JOIN dbo.Room rm  ON rm.Room_ID = r.Room_ID
            ORDER BY r.Reservation_Date DESC, r.Reservation_ID DESC;";

        private const string RecentTransactionsSql = @"
            SELECT TOP 8
                   p.Payment_ID AS [ID],
                   g.Full_Name AS [Guest],
                   p.Amount AS [Amount (ETB)],
                   p.Payment_Method AS [Method],
                   CONVERT(VARCHAR(16), p.Payment_Date, 120) AS [Date]
            FROM dbo.Payments p
            JOIN dbo.Billing b     ON b.Bill_ID = p.Bill_ID
            JOIN dbo.Reservation r ON r.Reservation_ID = b.Reservation_ID
            JOIN dbo.Guest g       ON g.Guest_ID = r.Guest_ID
            ORDER BY p.Payment_Date DESC, p.Payment_ID DESC;";

        private const string UpcomingCheckOutsSql = @"
            SELECT TOP 8
                   g.Full_Name AS [Guest],
                   rm.Room_Number AS [Room],
                   CONVERT(VARCHAR(10), r.Check_Out_Date, 23) AS [Check-out]
            FROM dbo.Reservation r
            JOIN dbo.Guest g ON g.Guest_ID = r.Guest_ID
            JOIN dbo.Room rm ON rm.Room_ID = r.Room_ID
            WHERE r.Reservation_Status = N'Checked-In'
            ORDER BY r.Check_Out_Date, r.Reservation_ID;";

        private static DataTable FillTable(SqlConnection conn, string sql)
        {
            var table = new DataTable();
            using var cmd = new SqlCommand(sql, conn);
            using var adapter = new SqlDataAdapter(cmd);
            adapter.Fill(table);
            return table;
        }
    }
}
