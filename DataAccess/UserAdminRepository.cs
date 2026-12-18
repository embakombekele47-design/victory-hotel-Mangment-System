using System.Data;
using Microsoft.Data.SqlClient;
using VictoryHotelManagementSystem.Models;

namespace VictoryHotelManagementSystem.DataAccess
{
    /// <summary>SQL for account administration. Parameterized queries; multi-step changes use transactions.</summary>
    public class UserAdminRepository
    {
        private const string Select = @"
            SELECT u.User_ID, u.Employee_ID, e.Full_Name, e.Position, u.Username, u.[Role],
                   u.Is_Active, e.Is_Active, u.Created_At, u.Last_Login
            FROM dbo.Users u
            JOIN dbo.Employee e ON e.Employee_ID = u.Employee_ID ";

        private static UserListItem Read(SqlDataReader r) => new()
        {
            UserId = r.GetInt32(0),
            EmployeeId = r.GetInt32(1),
            EmployeeName = r.GetString(2),
            Position = r.GetString(3),
            Username = r.GetString(4),
            Role = r.GetString(5),
            IsActive = r.GetBoolean(6),
            EmployeeActive = r.GetBoolean(7),
            CreatedAt = r.GetDateTime(8),
            LastLogin = r.IsDBNull(9) ? null : r.GetDateTime(9)
        };

        /// <param name="activeFilter">-1 = all, 1 = active only, 0 = disabled only</param>
        public List<UserListItem> Search(string search, string role, int activeFilter)
        {
            string sql = Select + @"
                WHERE (u.Username LIKE @Like OR e.Full_Name LIKE @Like
                       OR CAST(u.User_ID AS NVARCHAR(12)) = @Raw)
                  AND (@Role = N'' OR u.[Role] = @Role)
                  AND (@Active = -1 OR u.Is_Active = @Active)
                ORDER BY u.Is_Active DESC, u.Username;";

            string like = "%" + search.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";

            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Like", SqlDbType.NVarChar, 120).Value = like;
            cmd.Parameters.Add("@Raw", SqlDbType.NVarChar, 120).Value = search;
            cmd.Parameters.Add("@Role", SqlDbType.NVarChar, 30).Value = role;
            cmd.Parameters.Add("@Active", SqlDbType.Int).Value = activeFilter;

            var list = new List<UserListItem>();
            using SqlDataReader r = cmd.ExecuteReader();
            while (r.Read()) list.Add(Read(r));
            return list;
        }

        public UserListItem? GetById(int userId)
        {
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand(Select + "WHERE u.User_ID = @Id;", conn);
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = userId;
            using SqlDataReader r = cmd.ExecuteReader();
            return r.Read() ? Read(r) : null;
        }

        public List<EmployeeChoice> GetEmployeesWithoutAccount()
        {
            const string sql = @"
                SELECT e.Employee_ID, e.Full_Name, e.Position
                FROM dbo.Employee e
                WHERE e.Is_Active = 1
                  AND NOT EXISTS (SELECT 1 FROM dbo.Users u WHERE u.Employee_ID = e.Employee_ID)
                ORDER BY e.Full_Name;";

            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);

            var list = new List<EmployeeChoice>();
            using SqlDataReader r = cmd.ExecuteReader();
            while (r.Read())
                list.Add(new EmployeeChoice { Id = r.GetInt32(0), Name = r.GetString(1), Position = r.GetString(2) });
            return list;
        }

        // ------------------------------------------------------------------
        public (bool Ok, string Message) Create(int employeeId, string username, string passwordHash, string role)
        {
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using SqlTransaction tx = conn.BeginTransaction(IsolationLevel.Serializable);

            string position = "";
            bool employeeActive = false;

            using (var c = new SqlCommand(
                "SELECT Position, Is_Active FROM dbo.Employee WITH (UPDLOCK, HOLDLOCK) WHERE Employee_ID = @E;", conn, tx))
            {
                c.Parameters.Add("@E", SqlDbType.Int).Value = employeeId;
                using SqlDataReader r = c.ExecuteReader();
                if (!r.Read()) return (false, "Employee not found.");
                position = r.GetString(0);
                employeeActive = r.GetBoolean(1);
            }

            if (!employeeActive)
                return (false, "This employee is inactive. Activate the employee first.");
            if (role != position)
                return (false, $"The role must match the employee's position ({position}).");

            int byEmployee, byUsername;
            using (var c = new SqlCommand(@"
                SELECT (SELECT COUNT(*) FROM dbo.Users WITH (UPDLOCK, HOLDLOCK) WHERE Employee_ID = @E),
                       (SELECT COUNT(*) FROM dbo.Users WITH (UPDLOCK, HOLDLOCK) WHERE Username = @U);", conn, tx))
            {
                c.Parameters.Add("@E", SqlDbType.Int).Value = employeeId;
                c.Parameters.Add("@U", SqlDbType.NVarChar, 50).Value = username;
                using SqlDataReader r = c.ExecuteReader();
                r.Read();
                byEmployee = r.GetInt32(0);
                byUsername = r.GetInt32(1);
            }

            if (byEmployee > 0) return (false, "This employee already has a login account.");
            if (byUsername > 0) return (false, "This username is already used. Please choose another.");

            using (var ins = new SqlCommand(@"
                INSERT dbo.Users (Employee_ID, Username, [Password], [Role])
                VALUES (@E, @U, @P, @R);", conn, tx))
            {
                ins.Parameters.Add("@E", SqlDbType.Int).Value = employeeId;
                ins.Parameters.Add("@U", SqlDbType.NVarChar, 50).Value = username;
                ins.Parameters.Add("@P", SqlDbType.NVarChar, 256).Value = passwordHash;
                ins.Parameters.Add("@R", SqlDbType.NVarChar, 30).Value = role;
                ins.ExecuteNonQuery();
            }

            tx.Commit();
            return (true, "Account created.");
        }

        public (bool Ok, string Message) Update(int userId, int actingUserId, string username, string role)
        {
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using SqlTransaction tx = conn.BeginTransaction(IsolationLevel.Serializable);

            string oldRole = "", position = "";
            bool isActive = false;

            using (var c = new SqlCommand(@"
                SELECT u.[Role], u.Is_Active, e.Position
                FROM dbo.Users u WITH (UPDLOCK, HOLDLOCK)
                JOIN dbo.Employee e ON e.Employee_ID = u.Employee_ID
                WHERE u.User_ID = @Id;", conn, tx))
            {
                c.Parameters.Add("@Id", SqlDbType.Int).Value = userId;
                using SqlDataReader r = c.ExecuteReader();
                if (!r.Read()) return (false, "Account not found.");
                oldRole = r.GetString(0);
                isActive = r.GetBoolean(1);
                position = r.GetString(2);
            }

            if (role != position)
                return (false, $"The role must match the employee's position ({position}). " +
                               "To give a different role, change the position in Employees first.");

            if (userId == actingUserId && role != oldRole)
                return (false, "You cannot change the role of your own account.");

            if (oldRole == "Administrator" && role != "Administrator" && isActive &&
                !OtherActiveAdminExists(conn, tx, userId))
                return (false, "This is the last active administrator. The role cannot be changed.");

            using (var c = new SqlCommand(
                "SELECT COUNT(*) FROM dbo.Users WITH (UPDLOCK, HOLDLOCK) WHERE Username = @U AND User_ID <> @Id;", conn, tx))
            {
                c.Parameters.Add("@U", SqlDbType.NVarChar, 50).Value = username;
                c.Parameters.Add("@Id", SqlDbType.Int).Value = userId;
                if ((int)c.ExecuteScalar()! > 0)
                    return (false, "This username is already used. Please choose another.");
            }

            using (var upd = new SqlCommand(
                "UPDATE dbo.Users SET Username = @U, [Role] = @R WHERE User_ID = @Id;", conn, tx))
            {
                upd.Parameters.Add("@U", SqlDbType.NVarChar, 50).Value = username;
                upd.Parameters.Add("@R", SqlDbType.NVarChar, 30).Value = role;
                upd.Parameters.Add("@Id", SqlDbType.Int).Value = userId;
                upd.ExecuteNonQuery();
            }

            tx.Commit();
            return (true, "Account updated.");
        }

        public (bool Ok, string Message) SetActive(int userId, bool active)
        {
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using SqlTransaction tx = conn.BeginTransaction(IsolationLevel.Serializable);

            string role = "";
            bool isActive = false, employeeActive = false;

            using (var c = new SqlCommand(@"
                SELECT u.[Role], u.Is_Active, e.Is_Active
                FROM dbo.Users u WITH (UPDLOCK, HOLDLOCK)
                JOIN dbo.Employee e ON e.Employee_ID = u.Employee_ID
                WHERE u.User_ID = @Id;", conn, tx))
            {
                c.Parameters.Add("@Id", SqlDbType.Int).Value = userId;
                using SqlDataReader r = c.ExecuteReader();
                if (!r.Read()) return (false, "Account not found.");
                role = r.GetString(0);
                isActive = r.GetBoolean(1);
                employeeActive = r.GetBoolean(2);
            }

            if (active && !employeeActive)
                return (false, "The employee is inactive. Activate the employee first in Employees.");

            if (!active && role == "Administrator" && isActive && !OtherActiveAdminExists(conn, tx, userId))
                return (false, "This is the last active administrator. It cannot be disabled.");

            using (var upd = new SqlCommand("UPDATE dbo.Users SET Is_Active = @A WHERE User_ID = @Id;", conn, tx))
            {
                upd.Parameters.Add("@A", SqlDbType.Bit).Value = active;
                upd.Parameters.Add("@Id", SqlDbType.Int).Value = userId;
                upd.ExecuteNonQuery();
            }

            tx.Commit();
            return (true, active ? "Account activated." : "Account disabled. The user can no longer log in.");
        }

        public bool SetPassword(int userId, string passwordHash)
        {
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand("UPDATE dbo.Users SET [Password] = @P WHERE User_ID = @Id;", conn);
            cmd.Parameters.Add("@P", SqlDbType.NVarChar, 256).Value = passwordHash;
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = userId;
            return cmd.ExecuteNonQuery() > 0;
        }

        /// <summary>Deletes a login account (the employee record is kept).</summary>
        public (bool Ok, string Message) Delete(int userId, int actingUserId)
        {
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using SqlTransaction tx = conn.BeginTransaction(IsolationLevel.Serializable);

            string role = "";
            bool isActive = false;

            using (var c = new SqlCommand(
                "SELECT [Role], Is_Active FROM dbo.Users WITH (UPDLOCK, HOLDLOCK) WHERE User_ID = @Id;", conn, tx))
            {
                c.Parameters.Add("@Id", SqlDbType.Int).Value = userId;
                using SqlDataReader r = c.ExecuteReader();
                if (!r.Read()) return (false, "Account not found. It may have been deleted already.");
                role = r.GetString(0);
                isActive = r.GetBoolean(1);
            }

            if (userId == actingUserId)
                return (false, "You cannot delete your own account.");

            if (role == "Administrator" && isActive && !OtherActiveAdminExists(conn, tx, userId))
                return (false, "This is the last active administrator. It cannot be deleted.");

            using (var del = new SqlCommand("DELETE FROM dbo.Users WHERE User_ID = @Id;", conn, tx))
            {
                del.Parameters.Add("@Id", SqlDbType.Int).Value = userId;
                del.ExecuteNonQuery();
            }

            tx.Commit();
            return (true, "Account deleted. The employee record was kept.");
        }

        private static bool OtherActiveAdminExists(SqlConnection conn, SqlTransaction tx, int excludeUserId)
        {
            const string sql = @"
                SELECT COUNT(*)
                FROM dbo.Users u
                JOIN dbo.Employee e ON e.Employee_ID = u.Employee_ID
                WHERE u.[Role] = N'Administrator' AND u.Is_Active = 1 AND e.Is_Active = 1
                  AND u.User_ID <> @Id;";

            using var cmd = new SqlCommand(sql, conn, tx);
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = excludeUserId;
            return (int)cmd.ExecuteScalar()! > 0;
        }
    }
}