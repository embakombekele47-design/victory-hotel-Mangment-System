using System.Data;
using Microsoft.Data.SqlClient;
using VictoryHotelManagementSystem.Helpers;

namespace VictoryHotelManagementSystem.DataAccess
{
    /// <summary>Backup and restore. Runs on the master database because VictoryHotelDB is replaced during a restore.</summary>
    public class BackupRepository
    {
        public string DatabaseName => new SqlConnectionStringBuilder(AppConfig.ConnectionString).InitialCatalog;

        private static SqlConnection OpenMaster()
        {
            var b = new SqlConnectionStringBuilder(AppConfig.ConnectionString) { InitialCatalog = "master" };
            var conn = new SqlConnection(b.ConnectionString);
            conn.Open();
            return conn;
        }

        private static string Q(string name) => "[" + name.Replace("]", "]]") + "]";

        public string GetDefaultBackupFolder()
        {
            try
            {
                using SqlConnection conn = OpenMaster();
                using var cmd = new SqlCommand(
                    "SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS NVARCHAR(260));", conn);
                string? path = cmd.ExecuteScalar() as string;
                if (!string.IsNullOrWhiteSpace(path)) return path;
            }
            catch (SqlException) { }
            return @"C:\VictoryHotelBackups";
        }

        public void Backup(string path)
        {
            using SqlConnection conn = OpenMaster();
            using var cmd = new SqlCommand(
                $"BACKUP DATABASE {Q(DatabaseName)} TO DISK = @P WITH INIT, CHECKSUM;", conn)
            { CommandTimeout = 600 };
            cmd.Parameters.Add("@P", SqlDbType.NVarChar, 260).Value = path;
            cmd.ExecuteNonQuery();
        }

        /// <summary>Throws SqlException if the file is not a readable backup.</summary>
        public void Verify(string path)
        {
            using SqlConnection conn = OpenMaster();
            using var cmd = new SqlCommand("RESTORE VERIFYONLY FROM DISK = @P;", conn) { CommandTimeout = 600 };
            cmd.Parameters.Add("@P", SqlDbType.NVarChar, 260).Value = path;
            cmd.ExecuteNonQuery();
        }

        public string GetBackupDatabaseName(string path)
        {
            using SqlConnection conn = OpenMaster();
            using var cmd = new SqlCommand("RESTORE HEADERONLY FROM DISK = @P;", conn) { CommandTimeout = 120 };
            cmd.Parameters.Add("@P", SqlDbType.NVarChar, 260).Value = path;

            var table = new DataTable();
            using var adapter = new SqlDataAdapter(cmd);
            adapter.Fill(table);
            return table.Rows.Count > 0 ? Convert.ToString(table.Rows[0]["DatabaseName"]) ?? "" : "";
        }

        public void Restore(string path)
        {
            string db = DatabaseName;
            bool singleUser = false;

            using SqlConnection conn = OpenMaster();
            try
            {
                using (var a = new SqlCommand(
                    $"ALTER DATABASE {Q(db)} SET SINGLE_USER WITH ROLLBACK IMMEDIATE;", conn)
                { CommandTimeout = 120 })
                    a.ExecuteNonQuery();
                singleUser = true;

                using var restore = new SqlCommand(
                    $"RESTORE DATABASE {Q(db)} FROM DISK = @P WITH REPLACE, RECOVERY;", conn)
                { CommandTimeout = 1200 };
                restore.Parameters.Add("@P", SqlDbType.NVarChar, 260).Value = path;
                restore.ExecuteNonQuery();
            }
            finally
            {
                if (singleUser)
                {
                    try
                    {
                        using var m = new SqlCommand($"ALTER DATABASE {Q(db)} SET MULTI_USER;", conn);
                        m.ExecuteNonQuery();
                    }
                    catch (SqlException) { }
                }
                SqlConnection.ClearAllPools();      // old pooled connections point to the replaced database
            }
        }
    }
}