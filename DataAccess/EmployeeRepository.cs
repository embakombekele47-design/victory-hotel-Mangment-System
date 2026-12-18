using System.Data;
using Microsoft.Data.SqlClient;
using VictoryHotelManagementSystem.Models;

namespace VictoryHotelManagementSystem.DataAccess
{
    /// <summary>All SQL for the Employee table. Parameterized queries only.</summary>
    public class EmployeeRepository
    {
        /// <param name="activeFilter">-1 = all, 1 = active only, 0 = inactive only</param>
        public List<Employee> Search(string search, string position, int activeFilter)
        {
            const string sql = @"
                SELECT e.Employee_ID, e.Full_Name, e.Gender, e.Phone_Number, e.Position, e.Salary,
                       e.Hire_Date, e.Is_Active, e.Responsibilities, u.Username
                FROM dbo.Employee e
                LEFT JOIN dbo.Users u ON u.Employee_ID = e.Employee_ID
                WHERE (e.Full_Name LIKE @Like OR e.Phone_Number LIKE @Like OR e.Position LIKE @Like
                       OR CAST(e.Employee_ID AS NVARCHAR(12)) = @Raw)
                  AND (@Position = N'' OR e.Position = @Position)
                  AND (@Active = -1 OR e.Is_Active = @Active)
                ORDER BY e.Is_Active DESC, e.Full_Name;";

            string like = "%" + search.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";

            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Like", SqlDbType.NVarChar, 120).Value = like;
            cmd.Parameters.Add("@Raw", SqlDbType.NVarChar, 120).Value = search;
            cmd.Parameters.Add("@Position", SqlDbType.NVarChar, 30).Value = position;
            cmd.Parameters.Add("@Active", SqlDbType.Int).Value = activeFilter;

            var list = new List<Employee>();
            using SqlDataReader r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new Employee
                {
                    EmployeeId = r.GetInt32(0),
                    FullName = r.GetString(1),
                    Gender = r.GetString(2),
                    Phone = r.GetString(3),
                    Position = r.GetString(4),
                    Salary = r.GetDecimal(5),
                    HireDate = r.GetDateTime(6),
                    IsActive = r.GetBoolean(7),
                    Responsibilities = r.IsDBNull(8) ? null : r.GetString(8),
                    Username = r.IsDBNull(9) ? null : r.GetString(9)
                });
            }
            return list;
        }

        public int Insert(Employee e)
        {
            const string sql = @"
                INSERT dbo.Employee (Full_Name, Gender, Phone_Number, Position, Salary, Hire_Date, Responsibilities)
                VALUES (@Name, @Gender, @Phone, @Position, @Salary, @Hired, @Resp);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            AddParameters(cmd, e);
            return (int)cmd.ExecuteScalar()!;
        }

        public bool Update(Employee e)
        {
            const string sql = @"
                UPDATE dbo.Employee
                SET Full_Name = @Name, Gender = @Gender, Phone_Number = @Phone, Position = @Position,
                    Salary = @Salary, Hire_Date = @Hired, Responsibilities = @Resp
                WHERE Employee_ID = @Id;";

            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            AddParameters(cmd, e);
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = e.EmployeeId;
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool SetActive(int employeeId, bool active)
        {
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand("UPDATE dbo.Employee SET Is_Active = @A WHERE Employee_ID = @Id;", conn);
            cmd.Parameters.Add("@A", SqlDbType.Bit).Value = active;
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = employeeId;
            return cmd.ExecuteNonQuery() > 0;
        }

        /// <summary>Deletes an employee only if nothing in the system refers to them.</summary>
        public (bool Ok, string Message) Delete(int employeeId)
        {
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using SqlTransaction tx = conn.BeginTransaction(IsolationLevel.Serializable);

            const string checkSql = @"
                SELECT
                  (SELECT COUNT(*) FROM dbo.Users WHERE Employee_ID = @Id),
                  (SELECT COUNT(*) FROM dbo.Reservation WHERE Employee_ID = @Id)
                + (SELECT COUNT(*) FROM dbo.CheckInCheckOut WHERE Employee_ID = @Id OR Check_Out_Employee_ID = @Id)
                + (SELECT COUNT(*) FROM dbo.Billing WHERE Employee_ID = @Id)
                + (SELECT COUNT(*) FROM dbo.Payments WHERE Employee_ID = @Id);";

            using (var check = new SqlCommand(checkSql, conn, tx))
            {
                check.Parameters.Add("@Id", SqlDbType.Int).Value = employeeId;
                using SqlDataReader r = check.ExecuteReader();
                r.Read();
                int accounts = r.GetInt32(0);
                int history = r.GetInt32(1);

                if (accounts > 0)
                    return (false, "This employee has a login account and cannot be deleted. Deactivate the employee instead.");
                if (history > 0)
                    return (false, "This employee has work history (reservations, stays, bills or payments) and cannot be deleted. Deactivate the employee instead.");
            }

            using (var del = new SqlCommand("DELETE FROM dbo.Employee WHERE Employee_ID = @Id;", conn, tx))
            {
                del.Parameters.Add("@Id", SqlDbType.Int).Value = employeeId;
                if (del.ExecuteNonQuery() == 0)
                    return (false, "Employee not found. It may have been deleted already.");
            }

            tx.Commit();
            return (true, "Employee deleted.");
        }

        private static void AddParameters(SqlCommand cmd, Employee e)
        {
            cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = e.FullName;
            cmd.Parameters.Add("@Gender", SqlDbType.NVarChar, 10).Value = e.Gender;
            cmd.Parameters.Add("@Phone", SqlDbType.NVarChar, 20).Value = e.Phone;
            cmd.Parameters.Add("@Position", SqlDbType.NVarChar, 30).Value = e.Position;

            var salary = cmd.Parameters.Add("@Salary", SqlDbType.Decimal);
            salary.Precision = 10;
            salary.Scale = 2;
            salary.Value = e.Salary;

            cmd.Parameters.Add("@Hired", SqlDbType.Date).Value = e.HireDate.Date;
            cmd.Parameters.Add("@Resp", SqlDbType.NVarChar, 300).Value = (object?)e.Responsibilities ?? DBNull.Value;
        }
    }
}