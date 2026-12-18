using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using VictoryHotelManagementSystem.DataAccess;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.Security;

namespace VictoryHotelManagementSystem.BusinessLogic
{
    public class EmployeeService
    {
        private readonly EmployeeRepository _repo = new();

        /// <summary>Only administrators may see salaries.</summary>
        public static bool CanSeeSalary => SessionManager.CurrentUser?.Role == UserRoles.Administrator;

        public List<Employee> Search(string search, string position, int activeFilter)
        {
            SessionManager.Require(AppModule.Employees, AccessLevel.View);
            List<Employee> list = _repo.Search((search ?? "").Trim(), position ?? "", activeFilter);

            if (!CanSeeSalary)
                foreach (Employee e in list) e.Salary = 0m;      // protect sensitive data

            return list;
        }

        public OperationResult Add(Employee e) => Execute(() =>
        {
            SessionManager.Require(AppModule.Employees, AccessLevel.Edit);
            string? error = Validate(e);
            if (error != null) return OperationResult.Fail(error);

            _repo.Insert(e);
            return OperationResult.Ok("Employee added.");
        });

        public OperationResult Update(Employee e) => Execute(() =>
        {
            SessionManager.Require(AppModule.Employees, AccessLevel.Edit);
            string? error = Validate(e);
            if (error != null) return OperationResult.Fail(error);

            return _repo.Update(e)
                ? OperationResult.Ok("Employee updated.")
                : OperationResult.Fail("Employee not found. It may have been deleted.");
        });

        public OperationResult SetActive(int employeeId, bool active) => Execute(() =>
        {
            SessionManager.Require(AppModule.Employees, AccessLevel.Edit);

            if (!active && employeeId == SessionManager.CurrentUser!.EmployeeId)
                return OperationResult.Fail("You cannot deactivate your own employee record.");

            return _repo.SetActive(employeeId, active)
                ? OperationResult.Ok(active ? "Employee activated." : "Employee deactivated. They can no longer log in.")
                : OperationResult.Fail("Employee not found.");
        });

        public OperationResult Delete(int employeeId) => Execute(() =>
        {
            SessionManager.Require(AppModule.Employees, AccessLevel.Edit);

            if (employeeId == SessionManager.CurrentUser!.EmployeeId)
                return OperationResult.Fail("You cannot delete your own employee record.");

            var (ok, message) = _repo.Delete(employeeId);
            return new OperationResult(ok, message);
        });

        // ------------------------------------------------------------------
        private static string? Validate(Employee e)
        {
            e.FullName = (e.FullName ?? "").Trim();
            e.Phone = Regex.Replace(e.Phone ?? "", @"[\s\-()]", "");
            e.Responsibilities = string.IsNullOrWhiteSpace(e.Responsibilities) ? null : e.Responsibilities.Trim();

            if (e.FullName.Length == 0) return "Full name is required.";
            if (e.FullName.Length > 100) return "Full name must be 100 characters or fewer.";
            if (!GenderOptions.All.Contains(e.Gender)) return "Please choose a gender.";

            if (e.Phone.Length == 0) return "Phone number is required.";
            if (!Regex.IsMatch(e.Phone, @"^\+?[0-9]{9,15}$"))
                return "Phone number must have 9 to 15 digits (a leading + is allowed).";

            if (!EmployeePositions.All.Contains(e.Position)) return "Please choose a position.";
            if (e.Salary < 0) return "Salary cannot be negative.";
            if (e.Salary > 1_000_000m) return "Salary is too large (maximum 1,000,000).";
            if (e.HireDate.Date > DateTime.Today) return "Hire date cannot be in the future.";
            if (e.Responsibilities != null && e.Responsibilities.Length > 300)
                return "Responsibilities must be 300 characters or fewer.";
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
                return OperationResult.Fail("An employee with this phone number already exists.");
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                return OperationResult.Fail("This employee is linked to other records and cannot be changed this way.");
            }
            catch (SqlException ex) when (ex.Number == 207)
            {
                return OperationResult.Fail("The database is missing a column. Please run 04_Employee_Update.sql in SSMS.");
            }
            catch (SqlException)
            {
                return OperationResult.Fail("Database error. Please try again or contact the administrator.");
            }
        }
    }
}