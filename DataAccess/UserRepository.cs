using System.Data;
using Microsoft.Data.SqlClient;
using VictoryHotelManagementSystem.Models;

namespace VictoryHotelManagementSystem.DataAccess
{
    /// <summary>All SQL for the Users table. Parameterized queries only.</summary>
    public class UserRepository
    {
        public UserAccount? GetByUsername(string username)
        {
            const string sql = @"
                SELECT u.User_ID, u.Employee_ID, u.Username, u.[Password], u.[Role],
                       u.Is_Active AS UserActive, e.Is_Active AS EmployeeActive, e.Full_Name
                FROM dbo.Users u
                JOIN dbo.Employee e ON e.Employee_ID = u.Employee_ID
                WHERE u.Username = @Username;";

            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Username", SqlDbType.NVarChar, 50).Value = username;

            using SqlDataReader r = cmd.ExecuteReader();
            if (!r.Read()) return null;

            return new UserAccount
            {
                UserId = r.GetInt32(0),
                EmployeeId = r.GetInt32(1),
                Username = r.GetString(2),
                PasswordHash = r.GetString(3),
                Role = r.GetString(4),
                IsActive = r.GetBoolean(5) && r.GetBoolean(6),
                FullName = r.GetString(7)
            };
        }

        public void UpdateLastLogin(int userId)
        {
            const string sql = "UPDATE dbo.Users SET Last_Login = SYSDATETIME() WHERE User_ID = @Id;";
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = userId;
            cmd.ExecuteNonQuery();
        }

        public void SetPasswordHash(int userId, string hash)
        {
            const string sql = "UPDATE dbo.Users SET [Password] = @Hash WHERE User_ID = @Id;";
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@Hash", SqlDbType.NVarChar, 256).Value = hash;
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = userId;
            cmd.ExecuteNonQuery();
        }

        /// <summary>Users whose password is still the PENDING_HASH placeholder from the SQL script.</summary>
        public List<(int UserId, string Username)> GetUsersWithPendingPassword()
        {
            const string sql = "SELECT User_ID, Username FROM dbo.Users WHERE [Password] = N'PENDING_HASH';";
            var list = new List<(int, string)>();

            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            using SqlDataReader r = cmd.ExecuteReader();
            while (r.Read()) list.Add((r.GetInt32(0), r.GetString(1)));
            return list;
        }
    }
}