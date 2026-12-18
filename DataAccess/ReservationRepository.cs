using System.Data;
using Microsoft.Data.SqlClient;
using VictoryHotelManagementSystem.Models;

namespace VictoryHotelManagementSystem.DataAccess
{
    /// <summary>All SQL for reservations. Parameterized queries and stored procedures only.</summary>
    public class ReservationRepository
    {
        public List<Reservation> Search(string search, string status)
        {
            const string sql = @"
                SELECT r.Reservation_ID, r.Guest_ID, g.Full_Name, g.Phone_Number,
                       r.Room_ID, rm.Room_Number, rm.Room_Type,
                       r.Reservation_Date, r.Check_In_Date, r.Check_Out_Date,
                       r.Rate_Per_Night, r.Estimated_Amount, r.Reservation_Status,
                       e.Full_Name, r.Notes
                FROM dbo.Reservation r
                JOIN dbo.Guest g    ON g.Guest_ID = r.Guest_ID
                JOIN dbo.Room rm    ON rm.Room_ID = r.Room_ID
                JOIN dbo.Employee e ON e.Employee_ID = r.Employee_ID
                WHERE (g.Full_Name LIKE @Like OR g.Phone_Number LIKE @Like OR rm.Room_Number LIKE @Like
                       OR CAST(r.Reservation_ID AS NVARCHAR(12)) = @Raw)
                  AND (@Status = N'' OR r.Reservation_Status = @Status)
                ORDER BY r.Check_In_Date DESC, r.Reservation_ID DESC;";

            string like = "%" + search.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";

            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Like", SqlDbType.NVarChar, 120).Value = like;
            cmd.Parameters.Add("@Raw", SqlDbType.NVarChar, 120).Value = search;
            cmd.Parameters.Add("@Status", SqlDbType.NVarChar, 20).Value = status;

            var list = new List<Reservation>();
            using SqlDataReader r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new Reservation
                {
                    ReservationId = r.GetInt32(0),
                    GuestId = r.GetInt32(1),
                    GuestName = r.GetString(2),
                    GuestPhone = r.GetString(3),
                    RoomId = r.GetInt32(4),
                    RoomNumber = r.GetString(5),
                    RoomType = r.GetString(6),
                    ReservedOn = r.GetDateTime(7),
                    CheckIn = r.GetDateTime(8),
                    CheckOut = r.GetDateTime(9),
                    Rate = r.GetDecimal(10),
                    Estimated = r.GetDecimal(11),
                    Status = r.GetString(12),
                    EmployeeName = r.GetString(13),
                    Notes = r.IsDBNull(14) ? null : r.GetString(14)
                });
            }
            return list;
        }

        /// <summary>Rooms that are not in maintenance and have no overlapping active reservation.</summary>
        public List<Room> GetAvailableRooms(DateTime checkIn, DateTime checkOut, int excludeReservationId)
        {
            const string sql = @"
                SELECT rm.Room_ID, rm.Room_Number, rm.Room_Type, rm.Room_Price
                FROM dbo.Room rm
                WHERE rm.Room_Status <> N'Maintenance'
                  AND NOT EXISTS (
                      SELECT 1 FROM dbo.Reservation v
                      WHERE v.Room_ID = rm.Room_ID
                        AND v.Reservation_ID <> @Exclude
                        AND v.Reservation_Status IN (N'Pending', N'Confirmed', N'Checked-In')
                        AND @CheckIn  < v.Check_Out_Date
                        AND @CheckOut > v.Check_In_Date)
                ORDER BY rm.Room_Number;";

            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@CheckIn", SqlDbType.Date).Value = checkIn.Date;
            cmd.Parameters.Add("@CheckOut", SqlDbType.Date).Value = checkOut.Date;
            cmd.Parameters.Add("@Exclude", SqlDbType.Int).Value = excludeReservationId;

            var list = new List<Room>();
            using SqlDataReader r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new Room
                {
                    RoomId = r.GetInt32(0),
                    RoomNumber = r.GetString(1),
                    RoomType = r.GetString(2),
                    Price = r.GetDecimal(3)
                });
            }
            return list;
        }

        public int Create(Reservation res, int employeeId)
        {
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand("dbo.sp_CreateReservation", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("@GuestID", SqlDbType.Int).Value = res.GuestId;
            cmd.Parameters.Add("@RoomID", SqlDbType.Int).Value = res.RoomId;
            cmd.Parameters.Add("@CheckIn", SqlDbType.Date).Value = res.CheckIn.Date;
            cmd.Parameters.Add("@CheckOut", SqlDbType.Date).Value = res.CheckOut.Date;
            cmd.Parameters.Add("@EmployeeID", SqlDbType.Int).Value = employeeId;
            cmd.Parameters.Add("@Status", SqlDbType.NVarChar, 20).Value = res.Status;
            cmd.Parameters.Add("@Notes", SqlDbType.NVarChar, 300).Value = (object?)res.Notes ?? DBNull.Value;

            var output = cmd.Parameters.Add("@NewReservationID", SqlDbType.Int);
            output.Direction = ParameterDirection.Output;

            cmd.ExecuteNonQuery();
            return (int)output.Value;
        }

        public void Update(Reservation res)
        {
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand("dbo.sp_UpdateReservation", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("@ReservationID", SqlDbType.Int).Value = res.ReservationId;
            cmd.Parameters.Add("@GuestID", SqlDbType.Int).Value = res.GuestId;
            cmd.Parameters.Add("@RoomID", SqlDbType.Int).Value = res.RoomId;
            cmd.Parameters.Add("@CheckIn", SqlDbType.Date).Value = res.CheckIn.Date;
            cmd.Parameters.Add("@CheckOut", SqlDbType.Date).Value = res.CheckOut.Date;
            cmd.Parameters.Add("@Status", SqlDbType.NVarChar, 20).Value = res.Status;
            cmd.Parameters.Add("@Notes", SqlDbType.NVarChar, 300).Value = (object?)res.Notes ?? DBNull.Value;
            cmd.ExecuteNonQuery();
        }

        public void Cancel(int reservationId)
        {
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand("dbo.sp_CancelReservation", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("@ReservationID", SqlDbType.Int).Value = reservationId;
            cmd.ExecuteNonQuery();
        }
    }
}