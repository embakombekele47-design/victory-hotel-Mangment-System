namespace VictoryHotelManagementSystem.Models
{
    /// <summary>One row of the Check-In list (arrivals) or the Check-Out list (in-house guests).</summary>
    public class StayItem
    {
        public int ReservationId { get; set; }
        public int GuestId { get; set; }
        public string GuestName { get; set; } = "";
        public string GuestPhone { get; set; } = "";
        public string RoomNumber { get; set; } = "";
        public string RoomType { get; set; } = "";
        public DateTime PlannedCheckIn { get; set; }
        public DateTime PlannedCheckOut { get; set; }
        public decimal Rate { get; set; }
        public decimal Estimated { get; set; }
        public string RoomPhysicalStatus { get; set; } = "";

        // only for guests who are in the hotel
        public DateTime? ActualCheckIn { get; set; }
        public decimal BillTotal { get; set; }
        public decimal AmountPaid { get; set; }
        public string PaymentStatus { get; set; } = "";

        public int Nights => Math.Max(0, (PlannedCheckOut.Date - PlannedCheckIn.Date).Days);
        public decimal Balance => BillTotal - AmountPaid;

        /// <summary>True when this guest may be checked in right now.</summary>
        public bool CanCheckIn =>
            PlannedCheckIn.Date <= DateTime.Today &&
            PlannedCheckOut.Date > DateTime.Today &&
            RoomPhysicalStatus == "Available";

        public string ArrivalFlag
        {
            get
            {
                if (PlannedCheckIn.Date > DateTime.Today) return "Arrives later";
                if (PlannedCheckOut.Date <= DateTime.Today) return "Expired";
                if (RoomPhysicalStatus != "Available") return $"Room not ready ({RoomPhysicalStatus})";
                return "Ready";
            }
        }

        public string StayFlag
        {
            get
            {
                if (PlannedCheckOut.Date < DateTime.Today) return "Overdue";
                if (PlannedCheckOut.Date == DateTime.Today) return "Due today";
                return "In house";
            }
        }
    }
}