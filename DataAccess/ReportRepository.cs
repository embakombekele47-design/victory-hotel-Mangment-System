using System.Data;
using Microsoft.Data.SqlClient;
using VictoryHotelManagementSystem.Models;

namespace VictoryHotelManagementSystem.DataAccess
{
    /// <summary>All report queries. Read-only, parameterized. Dates are passed as parameters, never as text.</summary>
    public class ReportRepository
    {
        // @From = first day, @To = last day (inclusive), @ToEnd = day after @To (declared automatically)
        private static DataTable Run(string sql, DateTime from, DateTime to)
        {
            var table = new DataTable();
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand("DECLARE @ToEnd DATE = DATEADD(DAY, 1, @To);\n" + sql, conn);
            cmd.CommandTimeout = 60;
            cmd.Parameters.Add("@From", SqlDbType.Date).Value = from.Date;
            cmd.Parameters.Add("@To", SqlDbType.Date).Value = to.Date;
            using var adapter = new SqlDataAdapter(cmd);
            adapter.Fill(table);
            return table;
        }

        // ------------------------------------------------------------------ 1-4 revenue
        public DataTable Revenue(ReportKind kind, DateTime from, DateTime to)
        {
            // These fragments are fixed text chosen by the program (never user input).
            string start = kind switch
            {
                ReportKind.WeeklyRevenue => "DATEADD(DAY, -(DATEDIFF(DAY, 0, CAST(p.Payment_Date AS DATE)) % 7), CAST(p.Payment_Date AS DATE))",
                ReportKind.MonthlyRevenue => "DATEFROMPARTS(YEAR(p.Payment_Date), MONTH(p.Payment_Date), 1)",
                ReportKind.YearlyRevenue => "DATEFROMPARTS(YEAR(p.Payment_Date), 1, 1)",
                _ => "CAST(p.Payment_Date AS DATE)"
            };
            string label = kind switch
            {
                ReportKind.WeeklyRevenue => "N'Week of ' + CONVERT(VARCHAR(10), x.S, 23)",
                ReportKind.MonthlyRevenue => "CONVERT(VARCHAR(7), x.S, 23)",
                ReportKind.YearlyRevenue => "CAST(YEAR(x.S) AS VARCHAR(4))",
                _ => "CONVERT(VARCHAR(10), x.S, 23)"
            };

            string sql = $@"
                SELECT {label} AS [Period],
                       COUNT(*) AS [Payments],
                       SUM(CASE WHEN p.Payment_Method = N'Cash'   THEN p.Amount ELSE 0 END) AS [Cash (ETB)],
                       SUM(CASE WHEN p.Payment_Method = N'Card'   THEN p.Amount ELSE 0 END) AS [Card (ETB)],
                       SUM(CASE WHEN p.Payment_Method = N'Online' THEN p.Amount ELSE 0 END) AS [Online (ETB)],
                       SUM(p.Amount) AS [Total (ETB)]
                FROM dbo.Payments p
                CROSS APPLY (SELECT {start} AS S) x
                WHERE p.Payment_Date >= @From AND p.Payment_Date < @ToEnd
                GROUP BY x.S
                ORDER BY x.S;";
            return Run(sql, from, to);
        }

        // ------------------------------------------------------------------ 5 occupancy
        public DataTable RoomOccupancy(DateTime from, DateTime to)
        {
            const string sql = @"
                SELECT rm.Room_Number AS [Room], rm.Room_Type AS [Type],
                       ISNULL(SUM(n.Nights), 0) AS [Nights occupied],
                       DATEDIFF(DAY, @From, @ToEnd) AS [Nights in period],
                       CAST(ISNULL(100.0 * SUM(n.Nights) / NULLIF(DATEDIFF(DAY, @From, @ToEnd), 0), 0) AS DECIMAL(5,1)) AS [Occupancy %]
                FROM dbo.Room rm
                LEFT JOIN dbo.Reservation r
                       ON r.Room_ID = rm.Room_ID
                      AND r.Reservation_Status IN (N'Checked-In', N'Checked-Out')
                      AND r.Check_In_Date < @ToEnd AND r.Check_Out_Date > @From
                CROSS APPLY (SELECT CASE WHEN r.Reservation_ID IS NULL THEN 0
                                         ELSE DATEDIFF(DAY,
                                              CASE WHEN r.Check_In_Date  > @From  THEN r.Check_In_Date  ELSE @From  END,
                                              CASE WHEN r.Check_Out_Date < @ToEnd THEN r.Check_Out_Date ELSE @ToEnd END)
                                    END AS Nights) n
                GROUP BY rm.Room_ID, rm.Room_Number, rm.Room_Type
                ORDER BY rm.Room_Number;";
            return Run(sql, from, to);
        }

        // ------------------------------------------------------------------ 6 available rooms
        public DataTable AvailableRooms(DateTime from, DateTime to)
        {
            const string sql = @"
                SELECT rm.Room_Number AS [Room], rm.Room_Type AS [Type],
                       rm.Room_Price AS [Price (ETB)], ISNULL(rm.Description, N'') AS [Description]
                FROM dbo.Room rm
                WHERE rm.Room_Status <> N'Maintenance'
                  AND NOT EXISTS (SELECT 1 FROM dbo.Reservation v
                                  WHERE v.Room_ID = rm.Room_ID
                                    AND v.Reservation_Status IN (N'Pending', N'Confirmed', N'Checked-In')
                                    AND v.Check_In_Date < @ToEnd AND v.Check_Out_Date > @From)
                ORDER BY rm.Room_Number;";
            return Run(sql, from, to);
        }

        // ------------------------------------------------------------------ 7 reservations
        public DataTable Reservations(DateTime from, DateTime to)
        {
            const string sql = @"
                SELECT r.Reservation_ID AS [ID], g.Full_Name AS [Guest], rm.Room_Number AS [Room],
                       CONVERT(VARCHAR(10), r.Check_In_Date, 23)  AS [Check-in],
                       CONVERT(VARCHAR(10), r.Check_Out_Date, 23) AS [Check-out],
                       DATEDIFF(DAY, r.Check_In_Date, r.Check_Out_Date) AS [Nights],
                       r.Estimated_Amount AS [Total (ETB)],
                       r.Reservation_Status AS [Status], e.Full_Name AS [Booked by]
                FROM dbo.Reservation r
                JOIN dbo.Guest g    ON g.Guest_ID = r.Guest_ID
                JOIN dbo.Room rm    ON rm.Room_ID = r.Room_ID
                JOIN dbo.Employee e ON e.Employee_ID = r.Employee_ID
                WHERE r.Check_In_Date >= @From AND r.Check_In_Date < @ToEnd
                ORDER BY r.Check_In_Date, r.Reservation_ID;";
            return Run(sql, from, to);
        }

        // ------------------------------------------------------------------ 8 guest history
        public DataTable GuestHistory(DateTime from, DateTime to, bool includeFinance)
        {
            string paid = includeFinance
                ? @", ISNULL((SELECT SUM(p.Amount)
                              FROM dbo.Payments p
                              JOIN dbo.Billing b ON b.Bill_ID = p.Bill_ID
                              JOIN dbo.Reservation r2 ON r2.Reservation_ID = b.Reservation_ID
                              WHERE r2.Guest_ID = g.Guest_ID
                                AND r2.Check_In_Date >= @From AND r2.Check_In_Date < @ToEnd), 0) AS [Paid (ETB)]"
                : "";

            string sql = $@"
                SELECT g.Guest_ID AS [ID], g.Full_Name AS [Guest], g.Phone_Number AS [Phone],
                       ISNULL(g.City, N'') AS [City],
                       COUNT(r.Reservation_ID) AS [Reservations],
                       ISNULL(SUM(CASE WHEN r.Reservation_Status <> N'Cancelled'
                                       THEN DATEDIFF(DAY, r.Check_In_Date, r.Check_Out_Date) ELSE 0 END), 0) AS [Nights],
                       CONVERT(VARCHAR(10), MAX(r.Check_In_Date), 23) AS [Last check-in]
                       {paid}
                FROM dbo.Guest g
                JOIN dbo.Reservation r ON r.Guest_ID = g.Guest_ID
                                      AND r.Check_In_Date >= @From AND r.Check_In_Date < @ToEnd
                GROUP BY g.Guest_ID, g.Full_Name, g.Phone_Number, g.City
                ORDER BY COUNT(r.Reservation_ID) DESC, g.Full_Name;";
            return Run(sql, from, to);
        }

        // ------------------------------------------------------------------ 9 check-ins
        public DataTable CheckIns(DateTime from, DateTime to)
        {
            const string sql = @"
                SELECT s.Stay_ID AS [Stay], r.Reservation_ID AS [Res.], g.Full_Name AS [Guest],
                       rm.Room_Number AS [Room],
                       CONVERT(VARCHAR(16), s.Check_In_Time, 120) AS [Checked in at],
                       CONVERT(VARCHAR(10), r.Check_Out_Date, 23) AS [Planned check-out],
                       e.Full_Name AS [Handled by]
                FROM dbo.CheckInCheckOut s
                JOIN dbo.Reservation r ON r.Reservation_ID = s.Reservation_ID
                JOIN dbo.Guest g       ON g.Guest_ID = r.Guest_ID
                JOIN dbo.Room rm       ON rm.Room_ID = r.Room_ID
                JOIN dbo.Employee e    ON e.Employee_ID = s.Employee_ID
                WHERE s.Check_In_Time >= @From AND s.Check_In_Time < @ToEnd
                ORDER BY s.Check_In_Time, s.Stay_ID;";
            return Run(sql, from, to);
        }

        // ------------------------------------------------------------------ 10 check-outs
        public DataTable CheckOuts(DateTime from, DateTime to)
        {
            const string sql = @"
                SELECT s.Stay_ID AS [Stay], r.Reservation_ID AS [Res.], g.Full_Name AS [Guest],
                       rm.Room_Number AS [Room],
                       CONVERT(VARCHAR(16), s.Check_In_Time, 120)  AS [Checked in at],
                       CONVERT(VARCHAR(16), s.Check_Out_Time, 120) AS [Checked out at],
                       e.Full_Name AS [Handled by]
                FROM dbo.CheckInCheckOut s
                JOIN dbo.Reservation r ON r.Reservation_ID = s.Reservation_ID
                JOIN dbo.Guest g       ON g.Guest_ID = r.Guest_ID
                JOIN dbo.Room rm       ON rm.Room_ID = r.Room_ID
                JOIN dbo.Employee e    ON e.Employee_ID = s.Check_Out_Employee_ID
                WHERE s.Check_Out_Time IS NOT NULL
                  AND s.Check_Out_Time >= @From AND s.Check_Out_Time < @ToEnd
                ORDER BY s.Check_Out_Time, s.Stay_ID;";
            return Run(sql, from, to);
        }

        // ------------------------------------------------------------------ 11 payments
        public DataTable Payments(DateTime from, DateTime to)
        {
            const string sql = @"
                SELECT p.Payment_ID AS [ID], CONVERT(VARCHAR(16), p.Payment_Date, 120) AS [Date],
                       b.Bill_ID AS [Bill], g.Full_Name AS [Guest], p.Payment_Method AS [Method],
                       ISNULL(p.Reference_No, N'') AS [Reference],
                       p.Amount AS [Amount (ETB)], e.Full_Name AS [Received by]
                FROM dbo.Payments p
                JOIN dbo.Billing b     ON b.Bill_ID = p.Bill_ID
                JOIN dbo.Reservation r ON r.Reservation_ID = b.Reservation_ID
                JOIN dbo.Guest g       ON g.Guest_ID = r.Guest_ID
                JOIN dbo.Employee e    ON e.Employee_ID = p.Employee_ID
                WHERE p.Payment_Date >= @From AND p.Payment_Date < @ToEnd
                ORDER BY p.Payment_Date, p.Payment_ID;";
            return Run(sql, from, to);
        }

        // ------------------------------------------------------------------ 12 unpaid bills
        public DataTable UnpaidBills(DateTime from, DateTime to)
        {
            const string sql = @"
                SELECT b.Bill_ID AS [Bill], r.Reservation_ID AS [Res.], g.Full_Name AS [Guest],
                       g.Phone_Number AS [Phone], rm.Room_Number AS [Room],
                       CONVERT(VARCHAR(10), b.Bill_Date, 23) AS [Bill date],
                       b.Total_Amount AS [Total (ETB)], b.Amount_Paid AS [Paid (ETB)],
                       b.Total_Amount - b.Amount_Paid AS [Balance (ETB)],
                       b.Payment_Status AS [Status], r.Reservation_Status AS [Guest status]
                FROM dbo.Billing b
                JOIN dbo.Reservation r ON r.Reservation_ID = b.Reservation_ID
                JOIN dbo.Guest g       ON g.Guest_ID = r.Guest_ID
                JOIN dbo.Room rm       ON rm.Room_ID = r.Room_ID
                WHERE b.Payment_Status <> N'Paid'
                  AND b.Total_Amount - b.Amount_Paid > 0
                  AND b.Bill_Date >= @From AND b.Bill_Date < @ToEnd
                ORDER BY b.Bill_Date, b.Bill_ID;";
            return Run(sql, from, to);
        }

        // ------------------------------------------------------------------ 13 employees
        public DataTable Employees(DateTime from, DateTime to, bool includeSalary)
        {
            string salary = includeSalary ? ", e.Salary AS [Salary (ETB)]" : "";

            string sql = $@"
                SELECT e.Employee_ID AS [ID], e.Full_Name AS [Name], e.Position AS [Position],
                       e.Phone_Number AS [Phone],
                       CONVERT(VARCHAR(10), e.Hire_Date, 23) AS [Hired],
                       CASE WHEN e.Is_Active = 1 THEN N'Active' ELSE N'Inactive' END AS [Status],
                       ISNULL(u.Username, N'-') AS [Login]
                       {salary},
                       (SELECT COUNT(*) FROM dbo.Reservation r
                         WHERE r.Employee_ID = e.Employee_ID
                           AND r.Reservation_Date >= @From AND r.Reservation_Date < @ToEnd) AS [Reservations made],
                       (SELECT COUNT(*) FROM dbo.CheckInCheckOut s
                         WHERE s.Employee_ID = e.Employee_ID
                           AND s.Check_In_Time >= @From AND s.Check_In_Time < @ToEnd) AS [Check-ins],
                       (SELECT COUNT(*) FROM dbo.CheckInCheckOut s
                         WHERE s.Check_Out_Employee_ID = e.Employee_ID
                           AND s.Check_Out_Time >= @From AND s.Check_Out_Time < @ToEnd) AS [Check-outs]
                FROM dbo.Employee e
                LEFT JOIN dbo.Users u ON u.Employee_ID = e.Employee_ID
                ORDER BY e.Is_Active DESC, e.Full_Name;";
            return Run(sql, from, to);
        }
    }
}