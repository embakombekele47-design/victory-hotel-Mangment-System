using Microsoft.Data.SqlClient;
using VictoryHotelManagementSystem.Helpers;

namespace VictoryHotelManagementSystem.DataAccess
{
    public static class DbConnectionFactory
    {
        public static SqlConnection CreateConnection()
        {
            return new SqlConnection(AppConfig.ConnectionString);
        }

        public static (bool Success, string Message) TestConnection()
        {
            try
            {
                using SqlConnection conn = CreateConnection();
                conn.Open();

                using SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.Room", conn);
                int rooms = (int)cmd.ExecuteScalar()!;

                return (true, $"Connected successfully. Rooms in database: {rooms}");
            }
            catch (SqlException ex)
            {
                return (false, $"Database error ({ex.Number}): {ex.Message}");
            }
            catch (Exception ex)
            {
                return (false, $"Error: {ex.Message}");
            }
        }
    }
}