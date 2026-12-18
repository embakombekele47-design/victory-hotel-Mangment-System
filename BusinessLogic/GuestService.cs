using System.Data;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using VictoryHotelManagementSystem.DataAccess;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.Security;

namespace VictoryHotelManagementSystem.BusinessLogic
{
    public class GuestService
    {
        private readonly GuestRepository _repo = new();

        public List<Guest> Search(string search)
        {
            SessionManager.Require(AppModule.Guests, AccessLevel.View);
            return _repo.Search((search ?? "").Trim());
        }

        public OperationResult Add(Guest g) => Execute(() =>
        {
            SessionManager.Require(AppModule.Guests, AccessLevel.Edit);
            string? error = Validate(g);
            if (error != null) return OperationResult.Fail(error);

            _repo.Insert(g);
            return OperationResult.Ok("Guest registered.");
        });

        public OperationResult Update(Guest g) => Execute(() =>
        {
            SessionManager.Require(AppModule.Guests, AccessLevel.Edit);
            string? error = Validate(g);
            if (error != null) return OperationResult.Fail(error);

            return _repo.Update(g)
                ? OperationResult.Ok("Guest updated.")
                : OperationResult.Fail("Guest not found. It may have been deleted.");
        });

        public OperationResult Delete(int guestId) => Execute(() =>
        {
            SessionManager.Require(AppModule.Guests, AccessLevel.Edit);

            // Only the administrator may delete guest records
            if (SessionManager.CurrentUser!.Role != UserRoles.Administrator)
                return OperationResult.Fail("Only the administrator can delete guests.");

            var (ok, message) = _repo.Delete(guestId);
            return new OperationResult(ok, message);
        });

        public DataTable GetReservationHistory(int guestId)
        {
            SessionManager.Require(AppModule.Guests, AccessLevel.View);
            return _repo.GetReservationHistory(guestId);
        }

        /// <summary>Payment history is financial data, so it needs Billing access.</summary>
        public DataTable GetTransactionHistory(int guestId)
        {
            SessionManager.Require(AppModule.Guests, AccessLevel.View);
            if (!SessionManager.CanView(AppModule.Billing)) return new DataTable();
            return _repo.GetTransactionHistory(guestId);
        }

        // ------------------------------------------------------------------
        private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        private static string? Validate(Guest g)
        {
            g.FullName = (g.FullName ?? "").Trim();
            g.Phone = Regex.Replace(g.Phone ?? "", @"[\s\-()]", "");
            g.Email = Clean(g.Email);
            g.Address = Clean(g.Address);
            g.City = Clean(g.City);
            g.Region = Clean(g.Region);
            g.Country = (g.Country ?? "").Trim();

            if (g.FullName.Length == 0) return "Full name is required.";
            if (g.FullName.Length > 100) return "Full name must be 100 characters or fewer.";
            if (!GenderOptions.All.Contains(g.Gender)) return "Please choose a gender.";

            if (g.Phone.Length == 0) return "Phone number is required.";
            if (!Regex.IsMatch(g.Phone, @"^\+?[0-9]{9,15}$"))
                return "Phone number must have 9 to 15 digits (a leading + is allowed).";

            if (g.Email != null)
            {
                if (g.Email.Length > 100) return "Email must be 100 characters or fewer.";
                if (!Regex.IsMatch(g.Email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                    return "Email address is not valid.";
            }

            if (g.Address != null && g.Address.Length > 200) return "Address must be 200 characters or fewer.";
            if (g.City != null && g.City.Length > 60) return "City must be 60 characters or fewer.";
            if (g.Region != null && g.Region.Length > 60) return "Region must be 60 characters or fewer.";
            if (g.Country.Length == 0) return "Country is required.";
            if (g.Country.Length > 60) return "Country must be 60 characters or fewer.";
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
                return OperationResult.Fail("A guest with this phone number already exists.");
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                return OperationResult.Fail("This guest is linked to other records and cannot be changed this way.");
            }
            catch (SqlException)
            {
                return OperationResult.Fail("Database error. Please try again or contact the administrator.");
            }
        }
    }
}
