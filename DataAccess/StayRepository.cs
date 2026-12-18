using System.Data;
using Microsoft.Data.SqlClient;
using VictoryHotelManagementSystem.Models;

namespace VictoryHotelManagementSystem.DataAccess
{
    /// <summary>SQL for check-in / check-out. Uses the stored procedures for every change.</summary>
    public class StayRepository
    {
        private const string SearchFilter = @"
            (g.Full_Name LIKE @Like OR g.Phone_Number LIKE @Like OR rm.Room_Number LIKE @Like
             OR CAST(r.Reservation_ID AS NVARCHAR(12)) = @Raw)";

        private static string Like(string s) =>
            "%" + s.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";

        /// <summary>Confirmed reservations that have not expired: candidates for check-in.</summary>
        public List<StayItem> GetArrivals(string search)
        {
            string sql = $@"
                SELECT r.Reservation_ID, g.Guest_ID, g.Full_Name, g.Phone_Number,
                       rm.Room_Number, rm.Room_Type, r.Check_In_Date, r.Check_Out_Date,
                       r.Rate_Per_Night, r.Estimated_Amount, rm.Room_Status
                FROM dbo.Reservation r
                JOIN dbo.Guest g ON g.Guest_ID = r.Guest_ID
                JOIN dbo.Room rm ON rm.Room_ID = r.Room_ID
                WHERE r.Reservation_Status = N'Confirmed'
                  AND r.Check_Out_Date > CAST(GETDATE() AS DATE)
                  AND {SearchFilter}
                ORDER BY r.Check_In_Date, r.Reservation_ID;";

            var list = new List<StayItem>();
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Like", SqlDbType.NVarChar, 120).Value = Like(search);
            cmd.Parameters.Add("@Raw", SqlDbType.NVarChar, 120).Value = search;

            using SqlDataReader r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new StayItem
                {
                    ReservationId = r.GetInt32(0),
                    GuestId = r.GetInt32(1),
                    GuestName = r.GetString(2),
                    GuestPhone = r.GetString(3),
                    RoomNumber = r.GetString(4),
                    RoomType = r.GetString(5),
                    PlannedCheckIn = r.GetDateTime(6),
                    PlannedCheckOut = r.GetDateTime(7),
                    Rate = r.GetDecimal(8),
                    Estimated = r.GetDecimal(9),
                    RoomPhysicalStatus = r.GetString(10)
                });
            }
            return list;
        }

        /// <summary>Guests who are checked in now: candidates for check-out.</summary>
        public List<StayItem> GetInHouse(string search)
        {
            string sql = $@"
                SELECT r.Reservation_ID, g.Guest_ID, g.Full_Name, g.Phone_Number,
                       rm.Room_Number, rm.Room_Type, r.Check_In_Date, r.Check_Out_Date,
                       r.Rate_Per_Night, r.Estimated_Amount, rm.Room_Status,
                       s.Check_In_Time,
                       ISNULL(b.Total_Amount, 0), ISNULL(b.Amount_Paid, 0), ISNULL(b.Payment_Status, N'')
                FROM dbo.Reservation r
                JOIN dbo.Guest g ON g.Guest_ID = r.Guest_ID
                JOIN dbo.Room rm ON rm.Room_ID = r.Room_ID
                JOIN dbo.CheckInCheckOut s ON s.Reservation_ID = r.Reservation_ID AND s.Check_Out_Time IS NULL
                LEFT JOIN dbo.Billing b ON b.Reservation_ID = r.Reservation_ID
                WHERE r.Reservation_Status = N'Checked-In'
                  AND {SearchFilter}
                ORDER BY r.Check_Out_Date, r.Reservation_ID;";

            var list = new List<StayItem>();
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Like", SqlDbType.NVarChar, 120).Value = Like(search);
            cmd.Parameters.Add("@Raw", SqlDbType.NVarChar, 120).Value = search;

            using SqlDataReader r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new StayItem
                {
                    ReservationId = r.GetInt32(0),
                    GuestId = r.GetInt32(1),
                    GuestName = r.GetString(2),
                    GuestPhone = r.GetString(3),
                    RoomNumber = r.GetString(4),
                    RoomType = r.GetString(5),
                    PlannedCheckIn = r.GetDateTime(6),
                    PlannedCheckOut = r.GetDateTime(7),
                    Rate = r.GetDecimal(8),
                    Estimated = r.GetDecimal(9),
                    RoomPhysicalStatus = r.GetString(10),
                    ActualCheckIn = r.GetDateTime(11),
                    BillTotal = r.GetDecimal(12),
                    AmountPaid = r.GetDecimal(13),
                    PaymentStatus = r.GetString(14)
                });
            }
            return list;
        }

        public void CheckIn(int reservationId, int employeeId)
        {
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand("dbo.sp_CheckIn", conn) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("@ReservationID", SqlDbType.Int).Value = reservationId;
            cmd.Parameters.Add("@EmployeeID", SqlDbType.Int).Value = employeeId;
            cmd.ExecuteNonQuery();
        }

        /// <summary>Checks the guest out and returns the final bill figures.</summary>
        public (decimal Total, decimal Paid, string Status) CheckOut(int reservationId, int employeeId, bool sendToMaintenance)
        {
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();

            using (var cmd = new SqlCommand("dbo.sp_CheckOut", conn) { CommandType = CommandType.StoredProcedure })
            {
                cmd.Parameters.Add("@ReservationID", SqlDbType.Int).Value = reservationId;
                cmd.Parameters.Add("@EmployeeID", SqlDbType.Int).Value = employeeId;
                cmd.Parameters.Add("@SendToMaintenance", SqlDbType.Bit).Value = sendToMaintenance;
                cmd.ExecuteNonQuery();
            }

            using var bill = new SqlCommand(
                "SELECT Total_Amount, Amount_Paid, Payment_Status FROM dbo.Billing WHERE Reservation_ID = @Id;", conn);
            bill.Parameters.Add("@Id", SqlDbType.Int).Value = reservationId;
            using SqlDataReader r = bill.ExecuteReader();
            return r.Read() ? (r.GetDecimal(0), r.GetDecimal(1), r.GetString(2)) : (0m, 0m, "");
        }
    }
}