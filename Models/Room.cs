namespace VictoryHotelManagementSystem.Models
{
    public static class RoomTypes
    {
        public static readonly string[] All = { "Single", "Double", "Suite" };
    }

    public static class RoomDisplayStatus
    {
        public static readonly string[] All = { "Available", "Occupied", "Reserved", "Maintenance" };
    }

    public class Room
    {
        public int RoomId { get; set; }
        public string RoomNumber { get; set; } = "";
        public string RoomType { get; set; } = "Single";
        public decimal Price { get; set; }
        public string PhysicalStatus { get; set; } = "Available";   // stored in the database
        public string? Description { get; set; }
        public string DisplayStatus { get; set; } = "Available";    // calculated (includes Reserved)
    }
}