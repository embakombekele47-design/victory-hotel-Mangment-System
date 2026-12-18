using System.Data;
using Microsoft.Data.SqlClient;

namespace VictoryHotelManagementSystem.DataAccess
{
    /// <summary>Reads and writes the key/value Settings table.</summary>
    public class SettingsRepository
    {
        public Dictionary<string, string> GetAll()
        {
            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using var cmd = new SqlCommand("SELECT Setting_Key, Setting_Value FROM dbo.Settings;", conn);

            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            using SqlDataReader r = cmd.ExecuteReader();
            while (r.Read()) map[r.GetString(0)] = r.GetString(1);
            return map;
        }

        public void Save(Dictionary<string, string> values)
        {
            const string sql = @"
                MERGE dbo.Settings AS t
                USING (SELECT @K AS K, @V AS V) AS s ON t.Setting_Key = s.K
                WHEN MATCHED THEN UPDATE SET Setting_Value = s.V
                WHEN NOT MATCHED THEN INSERT (Setting_Key, Setting_Value) VALUES (s.K, s.V);";

            using SqlConnection conn = DbConnectionFactory.CreateConnection();
            conn.Open();
            using SqlTransaction tx = conn.BeginTransaction();

            foreach (var pair in values)
            {
                using var cmd = new SqlCommand(sql, conn, tx);
                cmd.Parameters.Add("@K", SqlDbType.NVarChar, 50).Value = pair.Key;
                cmd.Parameters.Add("@V", SqlDbType.NVarChar, 200).Value = pair.Value;
                cmd.ExecuteNonQuery();
            }
            tx.Commit();
        }
    }
}
