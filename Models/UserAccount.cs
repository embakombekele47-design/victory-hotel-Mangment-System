namespace VictoryHotelManagementSystem.Models
{
    public static class UserRoles
    {
        public const string Administrator = "Administrator";
        public const string Receptionist = "Receptionist";
        public const string Accountant = "Accountant";
        public const string Manager = "Manager";
    }

    /// <summary>A login account joined with its employee name.</summary>
    public class UserAccount
    {
        public int UserId { get; set; }
        public int EmployeeId { get; set; }
        public string Username { get; set; } = "";
        public string FullName { get; set; } = "";
        public string Role { get; set; } = "";
        public bool IsActive { get; set; }
        public string PasswordHash { get; set; } = "";   // cleared before the user is stored in the session
    }
}
