using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using VictoryHotelManagementSystem.DataAccess;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.Security;

namespace VictoryHotelManagementSystem.BusinessLogic
{
    public class RoomService
    {
        private readonly RoomRepository _repo = new();

        public List<Room> Search(string search, string type, string status)
        {
            SessionManager.Require(AppModule.Rooms, AccessLevel.View);
            return _repo.Search((search ?? "").Trim(), type ?? "", status ?? "");
        }

        public OperationResult Add(Room room) => Execute(() =>
        {
            SessionManager.Require(AppModule.Rooms, AccessLevel.Edit);
            string? error = Validate(room);
            if (error != null) return OperationResult.Fail(error);

            _repo.Insert(room);
            return OperationResult.Ok("Room added.");
        });

        public OperationResult Update(Room room) => Execute(() =>
        {
            SessionManager.Require(AppModule.Rooms, AccessLevel.Edit);
            string? error = Validate(room);
            if (error != null) return OperationResult.Fail(error);

            return _repo.Update(room)
                ? OperationResult.Ok("Room updated.")
                : OperationResult.Fail("Room not found. It may have been deleted.");
        });

        public OperationResult Delete(int roomId) => Execute(() =>
        {
            SessionManager.Require(AppModule.Rooms, AccessLevel.Edit);
            var (ok, message) = _repo.Delete(roomId);
            return new OperationResult(ok, message);
        });

        public OperationResult SetMaintenance(int roomId, bool on) => Execute(() =>
        {
            SessionManager.Require(AppModule.Rooms, AccessLevel.Edit);
            var (ok, message) = _repo.SetMaintenance(roomId, on);
            return new OperationResult(ok, message);
        });

        // ------------------------------------------------------------------
        private static string? Validate(Room r)
        {
            r.RoomNumber = (r.RoomNumber ?? "").Trim().ToUpperInvariant();
            r.Description = string.IsNullOrWhiteSpace(r.Description) ? null : r.Description.Trim();

            if (r.RoomNumber.Length == 0) return "Room number is required.";
            if (r.RoomNumber.Length > 10) return "Room number must be 10 characters or fewer.";
            if (!Regex.IsMatch(r.RoomNumber, "^[A-Z0-9-]+$"))
                return "Room number may contain only letters, digits and '-'.";
            if (!RoomTypes.All.Contains(r.RoomType)) return "Please choose a valid room type.";
            if (r.Price <= 0) return "Price must be greater than zero.";
            if (r.Price > 1_000_000m) return "Price is too large (maximum 1,000,000).";
            if (r.Description != null && r.Description.Length > 200)
                return "Description must be 200 characters or fewer.";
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
                return OperationResult.Fail("A room with this number already exists.");
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                return OperationResult.Fail("This room is linked to other records and cannot be changed this way.");
            }
            catch (SqlException)
            {
                return OperationResult.Fail("Database error. Please try again or contact the administrator.");
            }
        }
    }
}