using System.Data;
using Microsoft.Data.SqlClient;
using VictoryHotelManagementSystem.Models;

namespace VictoryHotelManagementSystem.DataAccess
{
    /// <summary>All SQL for bills and payments. Parameterized queries and stored procedures only.</summary>
    public class BillingRepository
    {
        private const string BillSelect = @"
            SELECT b.Bill_ID, b.Reservation_ID, g.Full_Name, g.Phone_Number,
                   rm.Room_Number, rm.Room_Type, r.Check_In_Date, r.Check_Out_Date, r.Rate_Per_Night,
                   b.Bill_Date, b.Room_Charges, b.Service_Charges, b.Tax_Amount, b.Total_Amount,
                   b.Amount_Paid, b.Payment_Method, b.Payment_Status, r.Reservation_Status
            FROM dbo.Billing b
            JOIN dbo.Reservation r ON r.Reservation_ID = b.Reservation_ID
            JOIN dbo.Guest g       ON g.Guest_ID = r.Guest_ID
            JOIN dbo.Room rm       ON rm.Room_ID = r.Room_ID ";

        private static Bill ReadBill(SqlDataReader r) => new()
        {
            BillId = r.GetInt32(0),
            ReservationId = r.GetInt32(1),
            GuestName = r.GetString(2),
            GuestPhone = r.GetString(3),
            RoomNumber = r.GetString(4),
            RoomType = r.GetString(5),
            CheckIn = r.GetDateTime(6),
            CheckOut = r.GetDateTime(7),
            Rate = r.GetDecimal(8),
            BillDate = r.GetDateTime(9),
            RoomCharges = r.GetDecimal(10),
            ServiceCharges = r.GetDecimal(11),
            Tax = r.GetDecimal(12),
            Total = r.GetDecimal(13),
            Paid = r.GetDecimal(14),
            LastMethod = r.IsDBNull(15) ? null : r.GetString(15),
            Status = r.GetString(16),
            ReservationStatus = r.GetString(17)
        };

        public List<Bill> Search(string search, string status, bool outstandingOnly)
        {
            string sql = BillSelect + @"
                WHERE (g.Full_Name LIKE @Like OR g.Phone_Number LIKE @Like OR rm.Room_Number LIKE @Like
                       OR CAST(b.Bill_ID AS NVARCHAR(12)) = @Raw
                       OR CAST(b.Reservation_ID AS NVARCHAR(12)) = @Raw)
                  AND (@Status = N'' OR b.Payment_Status = @Status)
                  AND (@Outstanding = 0 OR b.Payment_Status <> N'Paid')
                ORDER BY b.Bill_Date DESC, b.Bill_ID DESC;";

            string like = "%" + search.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";

            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Like", SqlDbType.NVarChar, 120).Value = like;
            cmd.Parameters.Add("@Raw", SqlDbType.NVarChar, 120).Value = search;
            cmd.Parameters.Add("@Status", SqlDbType.NVarChar, 20).Value = status;
            cmd.Parameters.Add("@Outstanding", SqlDbType.Bit).Value = outstandingOnly;

            var list = new List<Bill>();
            using SqlDataReader r = cmd.ExecuteReader();
            while (r.Read()) list.Add(ReadBill(r));
            return list;
        }

        public Bill? GetBill(int billId)
        {
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand(BillSelect + "WHERE b.Bill_ID = @Id;", conn);
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = billId;
            using SqlDataReader r = cmd.ExecuteReader();
            return r.Read() ? ReadBill(r) : null;
        }

        public List<BillLine> GetLines(int billId)
        {
            const string sql = @"
                SELECT s.Service_Name, i.Quantity, i.Unit_Price, i.Line_Total, i.Added_At
                FROM dbo.BillItems i
                JOIN dbo.HotelServices s ON s.Service_ID = i.Service_ID
                WHERE i.Bill_ID = @Id
                ORDER BY i.Added_At, i.Item_ID;";

            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = billId;

            var list = new List<BillLine>();
            using SqlDataReader r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new BillLine
                {
                    ServiceName = r.GetString(0),
                    Quantity = r.GetInt32(1),
                    UnitPrice = r.GetDecimal(2),
                    LineTotal = r.GetDecimal(3),
                    AddedAt = r.GetDateTime(4)
                });
            }
            return list;
        }

        /// <summary>Newest payment first.</summary>
        public List<PaymentRecord> GetPayments(int billId)
        {
            const string sql = @"
                SELECT p.Payment_ID, p.Bill_ID, p.Amount, p.Payment_Method, p.Payment_Date,
                       p.Reference_No, e.Full_Name
                FROM dbo.Payments p
                JOIN dbo.Employee e ON e.Employee_ID = p.Employee_ID
                WHERE p.Bill_ID = @Id
                ORDER BY p.Payment_Date DESC, p.Payment_ID DESC;";

            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = billId;

            var list = new List<PaymentRecord>();
            using SqlDataReader r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new PaymentRecord
                {
                    PaymentId = r.GetInt32(0),
                    BillId = r.GetInt32(1),
                    Amount = r.GetDecimal(2),
                    Method = r.GetString(3),
                    PaidOn = r.GetDateTime(4),
                    Reference = r.IsDBNull(5) ? null : r.GetString(5),
                    EmployeeName = r.GetString(6)
                });
            }
            return list;
        }

        public List<HotelService> GetServices()
        {
            const string sql = @"
                SELECT Service_ID, Service_Name, Unit_Price
                FROM dbo.HotelServices WHERE Is_Active = 1 ORDER BY Service_Name;";

            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);

            var list = new List<HotelService>();
            using SqlDataReader r = cmd.ExecuteReader();
            while (r.Read())
                list.Add(new HotelService { ServiceId = r.GetInt32(0), Name = r.GetString(1), UnitPrice = r.GetDecimal(2) });
            return list;
        }

        public Dictionary<string, string> GetSettings()
        {
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand("SELECT Setting_Key, Setting_Value FROM dbo.Settings;", conn);

            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            using SqlDataReader r = cmd.ExecuteReader();
            while (r.Read()) map[r.GetString(0)] = r.GetString(1);
            return map;
        }

        public void AddService(int billId, int serviceId, int quantity)
        {
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand("dbo.sp_AddBillService", conn) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("@BillID", SqlDbType.Int).Value = billId;
            cmd.Parameters.Add("@ServiceID", SqlDbType.Int).Value = serviceId;
            cmd.Parameters.Add("@Quantity", SqlDbType.Int).Value = quantity;
            cmd.ExecuteNonQuery();
        }

        public void RecordPayment(int billId, decimal amount, string method, int employeeId, string? reference)
        {
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand("dbo.sp_RecordPayment", conn) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("@BillID", SqlDbType.Int).Value = billId;

            var amt = cmd.Parameters.Add("@Amount", SqlDbType.Decimal);
            amt.Precision = 12;
            amt.Scale = 2;
            amt.Value = amount;

            cmd.Parameters.Add("@Method", SqlDbType.NVarChar, 20).Value = method;
            cmd.Parameters.Add("@EmployeeID", SqlDbType.Int).Value = employeeId;
            cmd.Parameters.Add("@ReferenceNo", SqlDbType.NVarChar, 50).Value = (object?)reference ?? DBNull.Value;
            cmd.ExecuteNonQuery();
        }
    }
}