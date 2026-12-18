using System.Data;
using Microsoft.Data.SqlClient;
using VictoryHotelManagementSystem.Models;

namespace VictoryHotelManagementSystem.DataAccess
{
    /// <summary>All SQL for the Guest table. Parameterized queries only.</summary>
    public class GuestRepository
    {
        public List<Guest> Search(string search)
        {
            const string sql = @"
                SELECT g.Guest_ID, g.Full_Name, g.Gender, g.Phone_Number, g.Email, g.[Address],
                       g.City, g.Region, g.Country,
                       (SELECT COUNT(*) FROM dbo.Reservation r WHERE r.Guest_ID = g.Guest_ID) AS ResCount
                FROM dbo.Guest g
                WHERE g.Full_Name LIKE @Like
                   OR g.Phone_Number LIKE @Like
                   OR CAST(g.Guest_ID AS NVARCHAR(12)) = @Raw
                ORDER BY g.Full_Name;";

            string like = "%" + search.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";

            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Like", SqlDbType.NVarChar, 120).Value = like;
            cmd.Parameters.Add("@Raw", SqlDbType.NVarChar, 120).Value = search;

            var list = new List<Guest>();
            using SqlDataReader r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new Guest
                {
                    GuestId = r.GetInt32(0),
                    FullName = r.GetString(1),
                    Gender = r.GetString(2),
                    Phone = r.GetString(3),
                    Email = r.IsDBNull(4) ? null : r.GetString(4),
                    Address = r.IsDBNull(5) ? null : r.GetString(5),
                    City = r.IsDBNull(6) ? null : r.GetString(6),
                    Region = r.IsDBNull(7) ? null : r.GetString(7),
                    Country = r.GetString(8),
                    ReservationCount = r.GetInt32(9)
                });
            }
            return list;
        }

        public int Insert(Guest g)
        {
            const string sql = @"
                INSERT dbo.Guest (Full_Name, Gender, Phone_Number, Email, [Address], City, Region, Country)
                VALUES (@Name, @Gender, @Phone, @Email, @Address, @City, @Region, @Country);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            AddParameters(cmd, g);
            return (int)cmd.ExecuteScalar()!;
        }

        public bool Update(Guest g)
        {
            const string sql = @"
                UPDATE dbo.Guest
                SET Full_Name = @Name, Gender = @Gender, Phone_Number = @Phone, Email = @Email,
                    [Address] = @Address, City = @City, Region = @Region, Country = @Country
                WHERE Guest_ID = @Id;";

            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            AddParameters(cmd, g);
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = g.GuestId;
            return cmd.ExecuteNonQuery() > 0;
        }

        /// <summary>Deletes a guest only if there is no reservation history.</summary>
        public (bool Ok, string Message) Delete(int guestId)
        {
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using SqlTransaction tx = conn.BeginTransaction(IsolationLevel.Serializable);

            using (var check = new SqlCommand(
                "SELECT COUNT(*) FROM dbo.Reservation WITH (UPDLOCK, HOLDLOCK) WHERE Guest_ID = @Id;", conn, tx))
            {
                check.Parameters.Add("@Id", SqlDbType.Int).Value = guestId;
                if ((int)check.ExecuteScalar()! > 0)
                    return (false, "This guest has reservation history and cannot be deleted.");
            }

            using (var del = new SqlCommand("DELETE FROM dbo.Guest WHERE Guest_ID = @Id;", conn, tx))
            {
                del.Parameters.Add("@Id", SqlDbType.Int).Value = guestId;
                if (del.ExecuteNonQuery() == 0)
                    return (false, "Guest not found. It may have been deleted already.");
            }

            tx.Commit();
            return (true, "Guest deleted.");
        }

        public DataTable GetReservationHistory(int guestId)
        {
            const string sql = @"
                SELECT r.Reservation_ID AS [ID],
                       rm.Room_Number   AS [Room],
                       rm.Room_Type     AS [Type],
                       CONVERT(VARCHAR(10), r.Check_In_Date, 23)  AS [Check-in],
                       CONVERT(VARCHAR(10), r.Check_Out_Date, 23) AS [Check-out],
                       DATEDIFF(DAY, r.Check_In_Date, r.Check_Out_Date) AS [Nights],
                       r.Estimated_Amount AS [Amount (ETB)],
                       r.Reservation_Status AS [Status]
                FROM dbo.Reservation r
                JOIN dbo.Room rm ON rm.Room_ID = r.Room_ID
                WHERE r.Guest_ID = @Id
                ORDER BY r.Check_In_Date DESC, r.Reservation_ID DESC;";
            return Fill(sql, guestId);
        }

        public DataTable GetTransactionHistory(int guestId)
        {
            const string sql = @"
                SELECT p.Payment_ID AS [ID],
                       r.Reservation_ID AS [Reservation],
                       p.Amount AS [Amount (ETB)],
                       p.Payment_Method AS [Method],
                       CONVERT(VARCHAR(16), p.Payment_Date, 120) AS [Date],
                       b.Payment_Status AS [Bill status]
                FROM dbo.Payments p
                JOIN dbo.Billing b     ON b.Bill_ID = p.Bill_ID
                JOIN dbo.Reservation r ON r.Reservation_ID = b.Reservation_ID
                WHERE r.Guest_ID = @Id
                ORDER BY p.Payment_Date DESC, p.Payment_ID DESC;";
            return Fill(sql, guestId);
        }

        private static DataTable Fill(string sql, int guestId)
        {
            var table = new DataTable();
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = guestId;
            using var adapter = new SqlDataAdapter(cmd);
            adapter.Fill(table);
            return table;
        }

        private static void AddParameters(SqlCommand cmd, Guest g)
        {
            cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = g.FullName;
            cmd.Parameters.Add("@Gender", SqlDbType.NVarChar, 10).Value = g.Gender;
            cmd.Parameters.Add("@Phone", SqlDbType.NVarChar, 20).Value = g.Phone;
            cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = (object?)g.Email ?? DBNull.Value;
            cmd.Parameters.Add("@Address", SqlDbType.NVarChar, 200).Value = (object?)g.Address ?? DBNull.Value;
            cmd.Parameters.Add("@City", SqlDbType.NVarChar, 60).Value = (object?)g.City ?? DBNull.Value;
            cmd.Parameters.Add("@Region", SqlDbType.NVarChar, 60).Value = (object?)g.Region ?? DBNull.Value;
            cmd.Parameters.Add("@Country", SqlDbType.NVarChar, 60).Value = g.Country;
        }
    }
}