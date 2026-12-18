namespace VictoryHotelManagementSystem.Models
{
    public static class EmployeePositions
    {
        public static readonly string[] All = { "Receptionist", "Manager", "Accountant", "Administrator" };
    }

    public class Employee
    {
        public int EmployeeId { get; set; }
        public string FullName { get; set; } = "";
        public string Gender { get; set; } = "Male";
        public string Phone { get; set; } = "";
        public string Position { get; set; } = "Receptionist";
        public decimal Salary { get; set; }
        public DateTime HireDate { get; set; } = DateTime.Today;
        public bool IsActive { get; set; } = true;
        public string? Responsibilities { get; set; }
        public string? Username { get; set; }

        public string StatusText => IsActive ? "Active" : "Inactive";
        public string AccountText => string.IsNullOrEmpty(Username) ? "-" : Username!;



    }
}
