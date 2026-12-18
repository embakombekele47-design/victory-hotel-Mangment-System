namespace VictoryHotelManagementSystem.Models
{
    public static class ReservationStatuses
    {
        public static readonly string[] All =
            { "Pending", "Confirmed", "Checked-In", "Checked-Out", "Cancelled" };

        /// <summary>Statuses a user may choose when creating or editing.</summary>
        public static readonly string[] Editable = { "Pending", "Confirmed" };

        public static bool IsEditable(string status) => Editable.Contains(status);
    }

    public class Reservation
    {
        public int ReservationId { get; set; }
        public int GuestId { get; set; }
        public string GuestName { get; set; } = "";
        public string GuestPhone { get; set; } = "";
        public int RoomId { get; set; }
        public string RoomNumber { get; set; } = "";
        public string RoomType { get; set; } = "";
        public DateTime ReservedOn { get; set; }
        public DateTime CheckIn { get; set; } = DateTime.Today;
        public DateTime CheckOut { get; set; } = DateTime.Today.AddDays(1);
        public decimal Rate { get; set; }
        public decimal Estimated { get; set; }
        public string Status { get; set; } = "Confirmed";
        public string EmployeeName { get; set; } = "";
        public string? Notes { get; set; }

        public int Nights => Math.Max(0, (CheckOut.Date - CheckIn.Date).Days);
    }
}