using Microsoft.Data.SqlClient;
using VictoryHotelManagementSystem.DataAccess;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.Security;

namespace VictoryHotelManagementSystem.BusinessLogic
{
    public class ReservationService
    {
        private readonly ReservationRepository _repo = new();
        private readonly GuestRepository _guests = new();

        public List<Reservation> Search(string search, string status)
        {
            SessionManager.Require(AppModule.Reservations, AccessLevel.View);
            return _repo.Search((search ?? "").Trim(), status ?? "");
        }

        public List<Guest> GetGuests()
        {
            SessionManager.Require(AppModule.Reservations, AccessLevel.Edit);
            return _guests.Search("");
        }

        public List<Room> GetAvailableRooms(DateTime checkIn, DateTime checkOut, int excludeReservationId)
        {
            SessionManager.Require(AppModule.Reservations, AccessLevel.Edit);
            if (checkOut.Date <= checkIn.Date) return new List<Room>();
            return _repo.GetAvailableRooms(checkIn, checkOut, excludeReservationId);
        }

        public OperationResult Create(Reservation res) => Execute(() =>
        {
            SessionManager.Require(AppModule.Reservations, AccessLevel.Edit);
            string? error = Validate(res);
            if (error != null) return OperationResult.Fail(error);

            if (res.CheckIn.Date < DateTime.Today)
                return OperationResult.Fail("Check-in date cannot be in the past.");

            int id = _repo.Create(res, SessionManager.CurrentUser!.EmployeeId);
            return OperationResult.Ok($"Reservation #{id} created.");
        });

        public OperationResult Update(Reservation res) => Execute(() =>
        {
            SessionManager.Require(AppModule.Reservations, AccessLevel.Edit);
            string? error = Validate(res);
            if (error != null) return OperationResult.Fail(error);

            _repo.Update(res);
            return OperationResult.Ok($"Reservation #{res.ReservationId} updated.");
        });

        public OperationResult Cancel(int reservationId) => Execute(() =>
        {
            SessionManager.Require(AppModule.Reservations, AccessLevel.Edit);
            _repo.Cancel(reservationId);
            return OperationResult.Ok($"Reservation #{reservationId} cancelled.");
        });

        // ------------------------------------------------------------------
        private static string? Validate(Reservation r)
        {
            r.Notes = string.IsNullOrWhiteSpace(r.Notes) ? null : r.Notes.Trim();

            if (r.GuestId <= 0) return "Please choose a guest.";
            if (r.RoomId <= 0) return "Please choose a room.";
            if (r.CheckOut.Date <= r.CheckIn.Date) return "Check-out date must be later than check-in date.";
            if ((r.CheckOut.Date - r.CheckIn.Date).Days > 365) return "A reservation cannot be longer than 365 nights.";
            if (!ReservationStatuses.IsEditable(r.Status)) return "Status must be Pending or Confirmed.";
            if (r.Notes != null && r.Notes.Length > 300) return "Notes must be 300 characters or fewer.";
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
            catch (SqlException ex) when (ex.Number >= 50000)
            {
                // our own business-rule messages from the stored procedures
                return OperationResult.Fail(ex.Message);
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                return OperationResult.Fail("The guest or room is not valid any more. Please refresh and try again.");
            }
            catch (SqlException)
            {
                return OperationResult.Fail("Database error. Please try again or contact the administrator.");
            }
        }
    }
}