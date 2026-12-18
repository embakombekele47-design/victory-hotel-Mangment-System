using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using VictoryHotelManagementSystem.DataAccess;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.Security;

namespace VictoryHotelManagementSystem.BusinessLogic
{
    public class UserService
    {
        private readonly UserAdminRepository _repo = new();
        private readonly UserRepository _auth = new();

        public List<UserListItem> Search(string search, string role, int activeFilter)
        {
            SessionManager.Require(AppModule.Users, AccessLevel.View);
            return _repo.Search((search ?? "").Trim(), role ?? "", activeFilter);
        }

        public List<EmployeeChoice> GetAvailableEmployees()
        {
            SessionManager.Require(AppModule.Users, AccessLevel.Edit);
            return _repo.GetEmployeesWithoutAccount();
        }

        public OperationResult Create(UserInput input) => Execute(() =>
        {
            SessionManager.Require(AppModule.Users, AccessLevel.Edit);

            input.Username = (input.Username ?? "").Trim();
            string? error = ValidateUsername(input.Username);
            if (error != null) return OperationResult.Fail(error);
            if (!AccountRoles.All.Contains(input.Role)) return OperationResult.Fail("Please choose a role.");
            if (input.EmployeeId <= 0) return OperationResult.Fail("Please choose an employee.");

            error = PasswordPolicy.Validate(input.Password, input.Username);
            if (error != null) return OperationResult.Fail(error);

            string hash = PasswordHasher.Hash(input.Password);
            var (ok, message) = _repo.Create(input.EmployeeId, input.Username, hash, input.Role);
            return new OperationResult(ok, ok ? $"Account '{input.Username}' created." : message);
        });

        public OperationResult Update(UserInput input) => Execute(() =>
        {
            SessionManager.Require(AppModule.Users, AccessLevel.Edit);

            input.Username = (input.Username ?? "").Trim();
            string? error = ValidateUsername(input.Username);
            if (error != null) return OperationResult.Fail(error);
            if (!AccountRoles.All.Contains(input.Role)) return OperationResult.Fail("Please choose a role.");

            var (ok, message) = _repo.Update(input.UserId, SessionManager.CurrentUser!.UserId, input.Username, input.Role);
            return new OperationResult(ok, message);
        });

        public OperationResult SetActive(int userId, bool active) => Execute(() =>
        {
            SessionManager.Require(AppModule.Users, AccessLevel.Edit);

            if (!active && userId == SessionManager.CurrentUser!.UserId)
                return OperationResult.Fail("You cannot disable your own account.");

            var (ok, message) = _repo.SetActive(userId, active);
            return new OperationResult(ok, message);
        });

        /// <summary>Administrator sets a new password for another user.</summary>
        public OperationResult ResetPassword(int userId, string newPassword) => Execute(() =>
        {
            SessionManager.Require(AppModule.Users, AccessLevel.Edit);

            UserListItem? target = _repo.GetById(userId);
            if (target == null) return OperationResult.Fail("Account not found.");

            string? error = PasswordPolicy.Validate(newPassword, target.Username);
            if (error != null) return OperationResult.Fail(error);

            return _repo.SetPassword(userId, PasswordHasher.Hash(newPassword))
                ? OperationResult.Ok($"Password for '{target.Username}' was reset.")
                : OperationResult.Fail("Account not found.");
        });

        /// <summary>Administrator deletes another user's login account.</summary>
        public OperationResult Delete(int userId) => Execute(() =>
        {
            SessionManager.Require(AppModule.Users, AccessLevel.Edit);

            if (userId == SessionManager.CurrentUser!.UserId)
                return OperationResult.Fail("You cannot delete your own account.");

            var (ok, message) = _repo.Delete(userId, SessionManager.CurrentUser.UserId);
            return new OperationResult(ok, message);
        });

        /// <summary>Any logged-in user changes their own password.</summary>
        public OperationResult ChangeOwnPassword(string currentPassword, string newPassword) => Execute(() =>
        {
            UserAccount me = SessionManager.CurrentUser
                ?? throw new UnauthorizedAccessException("You must be logged in.");

            UserAccount? stored = _auth.GetByUsername(me.Username);
            if (stored == null || !PasswordHasher.Verify(currentPassword ?? "", stored.PasswordHash))
                return OperationResult.Fail("The current password is not correct.");

            string? error = PasswordPolicy.Validate(newPassword, me.Username);
            if (error != null) return OperationResult.Fail(error);

            if (newPassword == currentPassword)
                return OperationResult.Fail("The new password must be different from the current one.");

            _auth.SetPasswordHash(me.UserId, PasswordHasher.Hash(newPassword));
            return OperationResult.Ok("Your password was changed.");
        });

        // ------------------------------------------------------------------
        private static string? ValidateUsername(string username)
        {
            if (username.Length == 0) return "Username is required.";
            if (!Regex.IsMatch(username, @"^[A-Za-z0-9._-]{3,50}$"))
                return "Username must be 3 to 50 characters: letters, digits, '.', '_' or '-'.";
            return null;
        }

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
            catch (SqlException ex) when (ex.Number is 2627 or 2601)
            {
                return OperationResult.Fail("This username is already used, or the employee already has an account.");
            }
            catch (SqlException)
            {
                return OperationResult.Fail("Database error. Please try again or contact the administrator.");
            }
        }
    }
}