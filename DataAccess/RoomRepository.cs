using System.Data;
using Microsoft.Data.SqlClient;
using VictoryHotelManagementSystem.Models;

namespace VictoryHotelManagementSystem.DataAccess
{
    /// <summary>All SQL for the Room table. Parameterized queries only.</summary>
    public class RoomRepository
    {
        private const string SearchSql = @"
            SELECT x.Room_ID, x.Room_Number, x.Room_Type, x.Room_Price, x.Room_Status, x.Description, x.Display_Status
            FROM (
                SELECT r.Room_ID, r.Room_Number, r.Room_Type, r.Room_Price, r.Room_Status, r.Description,
                       CASE
                         WHEN r.Room_Status = N'Occupied'    THEN N'Occupied'
                         WHEN r.Room_Status = N'Maintenance' THEN N'Maintenance'
                         WHEN EXISTS (SELECT 1 FROM dbo.Reservation v
                                      WHERE v.Room_ID = r.Room_ID
                                        AND v.Reservation_Status IN (N'Pending', N'Confirmed')
                                        AND v.Check_In_Date  <= CAST(GETDATE() AS DATE)
                                        AND v.Check_Out_Date >  CAST(GETDATE() AS DATE)) THEN N'Reserved'
                         ELSE N'Available'
                       END AS Display_Status
                FROM dbo.Room r
            ) x
            WHERE (x.Room_Number LIKE @Like OR ISNULL(x.Description, N'') LIKE @Like)
              AND (@Type   = N'' OR x.Room_Type = @Type)
              AND (@Status = N'' OR x.Display_Status = @Status)
            ORDER BY x.Room_Number;";

        public List<Room> Search(string search, string type, string status)
        {
            string like = "%" + search.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";

            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand(SearchSql, conn);
            cmd.Parameters.Add("@Like", SqlDbType.NVarChar, 120).Value = like;
            cmd.Parameters.Add("@Type", SqlDbType.NVarChar, 20).Value = type;
            cmd.Parameters.Add("@Status", SqlDbType.NVarChar, 20).Value = status;

            var list = new List<Room>();
            using SqlDataReader r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new Room
                {
                    RoomId = r.GetInt32(0),
                    RoomNumber = r.GetString(1),
                    RoomType = r.GetString(2),
                    Price = r.GetDecimal(3),
                    PhysicalStatus = r.GetString(4),
                    Description = r.IsDBNull(5) ? null : r.GetString(5),
                    DisplayStatus = r.GetString(6)
                });
            }
            return list;
        }

        public int Insert(Room room)
        {
            const string sql = @"
                INSERT dbo.Room (Room_Number, Room_Type, Room_Price, Room_Status, Description)
                VALUES (@Number, @Type, @Price, N'Available', @Desc);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            AddRoomParameters(cmd, room);
            return (int)cmd.ExecuteScalar()!;
        }

        public bool Update(Room room)
        {
            const string sql = @"
                UPDATE dbo.Room
                SET Room_Number = @Number, Room_Type = @Type, Room_Price = @Price, Description = @Desc
                WHERE Room_ID = @Id;";

            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            AddRoomParameters(cmd, room);
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = room.RoomId;
            return cmd.ExecuteNonQuery() > 0;
        }

        /// <summary>Deletes a room only if it has no reservation history.</summary>
        public (bool Ok, string Message) Delete(int roomId)
        {
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using SqlTransaction tx = conn.BeginTransaction(IsolationLevel.Serializable);

            using (var check = new SqlCommand(
                "SELECT COUNT(*) FROM dbo.Reservation WITH (UPDLOCK, HOLDLOCK) WHERE Room_ID = @Id;", conn, tx))
            {
                check.Parameters.Add("@Id", SqlDbType.Int).Value = roomId;
                if ((int)check.ExecuteScalar()! > 0)
                    return (false, "This room has reservation history and cannot be deleted. " +
                                   "You can set it to Maintenance instead.");
            }

            using (var del = new SqlCommand("DELETE FROM dbo.Room WHERE Room_ID = @Id;", conn, tx))
            {
                del.Parameters.Add("@Id", SqlDbType.Int).Value = roomId;
                if (del.ExecuteNonQuery() == 0)
                    return (false, "Room not found. It may have been deleted already.");
            }

            tx.Commit();
            return (true, "Room deleted.");
        }

        /// <summary>Sets a room to Maintenance (on = true) or back to Available (on = false), safely.</summary>
        public (bool Ok, string Message) SetMaintenance(int roomId, bool on)
        {
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using SqlTransaction tx = conn.BeginTransaction(IsolationLevel.Serializable);

            string? status;
            using (var cmd = new SqlCommand(
                "SELECT Room_Status FROM dbo.Room WITH (UPDLOCK, HOLDLOCK) WHERE Room_ID = @Id;", conn, tx))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = roomId;
                status = cmd.ExecuteScalar() as string;
            }

            if (status == null) return (false, "Room not found.");

            if (on)
            {
                if (status != "Available")
                    return (false, $"Only an available room can be set to maintenance. This room is {status}.");

                const string blockSql = @"
                    SELECT CASE WHEN EXISTS (
                        SELECT 1 FROM dbo.Reservation
                        WHERE Room_ID = @Id
                          AND Reservation_Status IN (N'Pending', N'Confirmed', N'Checked-In')
                          AND Check_Out_Date > CAST(GETDATE() AS DATE)) THEN 1 ELSE 0 END;";

                using (var block = new SqlCommand(blockSql, conn, tx))
                {
                    block.Parameters.Add("@Id", SqlDbType.Int).Value = roomId;
                    if ((int)block.ExecuteScalar()! == 1)
                        return (false, "This room has active or upcoming reservations, so it cannot be set to maintenance.");
                }
            }
            else if (status != "Maintenance")
            {
                return (false, "This room is not under maintenance.");
            }

            using (var upd = new SqlCommand("UPDATE dbo.Room SET Room_Status = @S WHERE Room_ID = @Id;", conn, tx))
            {
                upd.Parameters.Add("@S", SqlDbType.NVarChar, 20).Value = on ? "Maintenance" : "Available";
                upd.Parameters.Add("@Id", SqlDbType.Int).Value = roomId;
                upd.ExecuteNonQuery();
            }

            tx.Commit();
            return (true, on ? "Room set to maintenance." : "Room returned to service.");
        }

        private static void AddRoomParameters(SqlCommand cmd, Room room)
        {
            cmd.Parameters.Add("@Number", SqlDbType.NVarChar, 10).Value = room.RoomNumber;
            cmd.Parameters.Add("@Type", SqlDbType.NVarChar, 20).Value = room.RoomType;

            var price = cmd.Parameters.Add("@Price", SqlDbType.Decimal);
            price.Precision = 10;
            price.Scale = 2;
            price.Value = room.Price;

            cmd.Parameters.Add("@Desc", SqlDbType.NVarChar, 200).Value =
                (object?)room.Description ?? DBNull.Value;
        }
    }
}