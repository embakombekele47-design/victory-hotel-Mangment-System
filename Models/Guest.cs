namespace VictoryHotelManagementSystem.Models
{
    public static class GenderOptions
    {
        public static readonly string[] All = { "Male", "Female" };
    }

    public class Guest
    {
        public int GuestId { get; set; }
        public string FullName { get; set; } = "";
        public string Gender { get; set; } = "Male";
        public string Phone { get; set; } = "";
        public string? Email { get; set; }
        public string? Address { get; set; }
        public string? City { get; set; }
        public string? Region { get; set; }
        public string Country { get; set; } = "Ethiopia";
        public int ReservationCount { get; set; }
    }
}