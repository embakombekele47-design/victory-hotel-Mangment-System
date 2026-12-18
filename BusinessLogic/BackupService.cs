using Microsoft.Data.SqlClient;
using VictoryHotelManagementSystem.DataAccess;
using VictoryHotelManagementSystem.Security;

namespace VictoryHotelManagementSystem.BusinessLogic
{
    public class BackupService
    {
        private readonly BackupRepository _repo = new();

        public string SuggestPath()
        {
            SessionManager.Require(AppModule.Settings, AccessLevel.Edit);
            return Path.Combine(_repo.GetDefaultBackupFolder(),
                $"VictoryHotelDB_{DateTime.Now:yyyyMMdd_HHmm}.bak");
        }

        private static string? ValidatePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return "Please enter the backup file path.";
            path = path.Trim();
            if (path.Length > 255) return "The path is too long.";
            if (path.IndexOfAny(Path.GetInvalidPathChars()) >= 0) return "The path contains invalid characters.";
            if (!Path.IsPathRooted(path)) return "Please enter a full path (for example C:\\Backups\\file.bak).";
            if (!path.EndsWith(".bak", StringComparison.OrdinalIgnoreCase)) return "The file must end with .bak";
            return null;
        }

        public OperationResult Backup(string path) => Execute(() =>
        {
            SessionManager.Require(AppModule.Settings, AccessLevel.Edit);
            path = (path ?? "").Trim();
            string? error = ValidatePath(path);
            if (error != null) return OperationResult.Fail(error);

            _repo.Backup(path);
            return OperationResult.Ok("Backup completed:\n" + path);
        });

        public OperationResult Restore(string path) => Execute(() =>
        {
            SessionManager.Require(AppModule.Settings, AccessLevel.Edit);
            path = (path ?? "").Trim();
            string? error = ValidatePath(path);
            if (error != null) return OperationResult.Fail(error);

            _repo.Verify(path);

            string backupDb = _repo.GetBackupDatabaseName(path);
            if (!string.Equals(backupDb, _repo.DatabaseName, StringComparison.OrdinalIgnoreCase))
                return OperationResult.Fail($"This backup belongs to the database '{backupDb}', not '{_repo.DatabaseName}'.");

            // safety copy of the current data before it is replaced
            string safety = Path.Combine(_repo.GetDefaultBackupFolder(),
                $"VictoryHotelDB_before_restore_{DateTime.Now:yyyyMMdd_HHmmss}.bak");
            _repo.Backup(safety);

            _repo.Restore(path);
            return OperationResult.Ok("The database was restored.\nA copy of the previous data was saved:\n" + safety);
        });

        private static OperationResult Execute(Func<OperationResult> action)
        {
            try
            {
                return action();
            }
            catch (UnauthorizedAccessException ex)
            {
                return OperationResult.Fail(ex.Message);
            }
            catch (SqlException ex) when (ex.Number == 3201)
            {
                return OperationResult.Fail(
                    "SQL Server cannot open this file or folder.\n" +
                    "Use a folder that the SQL Server service can access (for example SQL Server's own Backup folder), " +
                    "and make sure the file exists.");
            }
            catch (SqlException ex) when (ex.Number is 3241 or 3242 or 3243 or 3013)
            {
                return OperationResult.Fail("This file is not a valid backup of the hotel database.");
            }
            catch (SqlException ex)
            {
                return OperationResult.Fail($"The operation failed (database error {ex.Number}). Please contact the administrator.");
            }
            catch (IOException)
            {
                return OperationResult.Fail("A file error occurred. Please check the path.");
            }
        }
    }
}