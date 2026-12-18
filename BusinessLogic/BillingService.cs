using Microsoft.Data.SqlClient;
using VictoryHotelManagementSystem.DataAccess;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.Security;

namespace VictoryHotelManagementSystem.BusinessLogic
{
    public class BillingService
    {
        private readonly BillingRepository _repo = new();

        /// <summary>Billing details are readable by anyone who may open Billing or Payments.</summary>
        private static void RequireAnyView()
        {
            if (!SessionManager.CanView(AppModule.Billing) && !SessionManager.CanView(AppModule.Payments))
                throw new UnauthorizedAccessException("You do not have permission to view billing information.");
        }

        public List<Bill> Search(AppModule module, string search, string status, bool outstandingOnly)
        {
            SessionManager.Require(module, AccessLevel.View);
            return _repo.Search((search ?? "").Trim(), status ?? "", outstandingOnly);
        }

        public Bill? GetBill(int billId)
        {
            RequireAnyView();
            return _repo.GetBill(billId);
        }

        public List<BillLine> GetLines(int billId)
        {
            RequireAnyView();
            return _repo.GetLines(billId);
        }

        public List<PaymentRecord> GetPayments(int billId)
        {
            RequireAnyView();
            return _repo.GetPayments(billId);
        }

        public Dictionary<string, string> GetSettings()
        {
            RequireAnyView();
            return _repo.GetSettings();
        }

        public List<HotelService> GetServices()
        {
            SessionManager.Require(AppModule.Billing, AccessLevel.Edit);
            return _repo.GetServices();
        }

        public OperationResult AddService(int billId, int serviceId, int quantity) => Execute(() =>
        {
            SessionManager.Require(AppModule.Billing, AccessLevel.Edit);
            if (quantity < 1 || quantity > 100)
                return OperationResult.Fail("Quantity must be between 1 and 100.");

            _repo.AddService(billId, serviceId, quantity);
            return OperationResult.Ok("Service added to the bill.");
        });

        public OperationResult RecordPayment(int billId, decimal amount, string method, string? reference) => Execute(() =>
        {
            SessionManager.Require(AppModule.Payments, AccessLevel.Edit);

            amount = Math.Round(amount, 2);
            reference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim();

            if (amount <= 0) return OperationResult.Fail("Payment amount must be greater than zero.");
            if (!PaymentMethods.All.Contains(method)) return OperationResult.Fail("Please choose a payment method.");
            if (reference != null && reference.Length > 50)
                return OperationResult.Fail("Reference must be 50 characters or fewer.");

            Bill? bill = _repo.GetBill(billId);
            if (bill == null) return OperationResult.Fail("Bill not found.");
            if (bill.Balance <= 0) return OperationResult.Fail("This bill is already fully paid.");
            if (amount > bill.Balance)
                return OperationResult.Fail(
                    $"The payment ({amount:N2}) is more than the outstanding balance ({bill.Balance:N2}).");

            _repo.RecordPayment(billId, amount, method, SessionManager.CurrentUser!.EmployeeId, reference);

            decimal remaining = bill.Balance - amount;
            return OperationResult.Ok(
                $"Payment of {amount:N2} ETB recorded.\nRemaining balance: {remaining:N2} ETB" +
                (remaining == 0 ? " (fully paid)" : ""));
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
            catch (SqlException ex) when (ex.Number >= 50000)
            {
                // our own business-rule messages from the stored procedures
                return OperationResult.Fail(ex.Message);
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                return OperationResult.Fail("The amounts are not valid for this bill. Please refresh and try again.");
            }
            catch (SqlException)
            {
                return OperationResult.Fail("Database error. Please try again or contact the administrator.");
            }
        }
    }
}