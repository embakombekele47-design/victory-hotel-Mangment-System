using Microsoft.Data.SqlClient;
using VictoryHotelManagementSystem.DataAccess;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.Security;

namespace VictoryHotelManagementSystem.BusinessLogic
{
    public class StayService
    {
        private readonly StayRepository _repo = new();

        public List<StayItem> GetArrivals(string search)
        {
            SessionManager.Require(AppModule.CheckIn, AccessLevel.View);
            return _repo.GetArrivals((search ?? "").Trim());
        }

        public List<StayItem> GetInHouse(string search)
        {
            SessionManager.Require(AppModule.CheckOut, AccessLevel.View);
            return _repo.GetInHouse((search ?? "").Trim());
        }

        public OperationResult CheckIn(int reservationId) => Execute(() =>
        {
            SessionManager.Require(AppModule.CheckIn, AccessLevel.Edit);
            _repo.CheckIn(reservationId, SessionManager.CurrentUser!.EmployeeId);
            return OperationResult.Ok($"Reservation #{reservationId} checked in. The room is now occupied.");
        });

        public OperationResult CheckOut(int reservationId, bool sendToMaintenance) => Execute(() =>
        {
            SessionManager.Require(AppModule.CheckOut, AccessLevel.Edit);
            var (total, paid, status) = _repo.CheckOut(
                reservationId, SessionManager.CurrentUser!.EmployeeId, sendToMaintenance);

            string room = sendToMaintenance ? "The room was sent to maintenance." : "The room is available again.";
            return OperationResult.Ok(
                $"Reservation #{reservationId} checked out. {room}\n\n" +
                $"Final bill: {total:N2} ETB\nPaid: {paid:N2} ETB\nBalance: {total - paid:N2} ETB ({status})");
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
            catch (SqlException ex) when (ex.Number is 2627 or 2601)
            {
                return OperationResult.Fail("This reservation already has a stay record or a bill.");
            }
            catch (SqlException)
            {
                return OperationResult.Fail("Database error. Please try again or contact the administrator.");
            }
        }
    }
}