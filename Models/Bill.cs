namespace VictoryHotelManagementSystem.Models
{
    public static class PaymentMethods
    {
        public static readonly string[] All = { "Cash", "Card", "Online" };
    }

    public class Bill
    {
        public int BillId { get; set; }
        public int ReservationId { get; set; }
        public string GuestName { get; set; } = "";
        public string GuestPhone { get; set; } = "";
        public string RoomNumber { get; set; } = "";
        public string RoomType { get; set; } = "";
        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }
        public decimal Rate { get; set; }
        public DateTime BillDate { get; set; }
        public decimal RoomCharges { get; set; }
        public decimal ServiceCharges { get; set; }
        public decimal Tax { get; set; }
        public decimal Total { get; set; }
        public decimal Paid { get; set; }
        public string? LastMethod { get; set; }
        public string Status { get; set; } = "Unpaid";
        public string ReservationStatus { get; set; } = "";

        public int Nights => Math.Max(0, (CheckOut.Date - CheckIn.Date).Days);
        public decimal Balance => Total - Paid;
    }

    public class BillLine
    {
        public string ServiceName { get; set; } = "";
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get; set; }
        public DateTime AddedAt { get; set; }
    }

    public class PaymentRecord
    {
        public int PaymentId { get; set; }
        public int BillId { get; set; }
        public decimal Amount { get; set; }
        public string Method { get; set; } = "";
        public DateTime PaidOn { get; set; }
        public string? Reference { get; set; }
        public string EmployeeName { get; set; } = "";
    }

    public class HotelService
    {
        public int ServiceId { get; set; }
        public string Name { get; set; } = "";
        public decimal UnitPrice { get; set; }

        public override string ToString() => $"{Name}  -  {UnitPrice:N2} ETB";
    }
}