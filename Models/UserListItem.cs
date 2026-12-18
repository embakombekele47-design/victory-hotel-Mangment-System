namespace VictoryHotelManagementSystem.Models
{
    public static class AccountRoles
    {
        public static readonly string[] All =
            { UserRoles.Administrator, UserRoles.Receptionist, UserRoles.Accountant, UserRoles.Manager };
    }

    /// <summary>One row of the user-management list (account + employee).</summary>
    public class UserListItem
    {
        public int UserId { get; set; }
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; } = "";
        public string Position { get; set; } = "";
        public string Username { get; set; } = "";
        public string Role { get; set; } = "";
        public bool IsActive { get; set; }
        public bool EmployeeActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLogin { get; set; }

        public string StatusText =>
            !IsActive ? "Disabled" : !EmployeeActive ? "Employee inactive" : "Active";

        public bool CanLogin => IsActive && EmployeeActive;

        public string LastLoginText => LastLogin?.ToString("yyyy-MM-dd HH:mm") ?? "never";
    }

    /// <summary>An active employee that does not have a login account yet.</summary>
    public class EmployeeChoice
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Position { get; set; } = "";

        public override string ToString() => $"{Name}  ({Position})";
    }

    /// <summary>Data entered in the create / edit account dialog.</summary>
    public class UserInput
    {
        public int UserId { get; set; }
        public int EmployeeId { get; set; }
        public string Username { get; set; } = "";
        public string Role { get; set; } = "";
        public string Password { get; set; } = "";
    }
}